using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Idempotent repair for tickets left with an empty <c>WorkflowStatusId</c> by the 13.0a schema migration.
/// Writes the status column only. Does not insert <see cref="TicketStatusHistory"/> or timeline rows.
/// </summary>
public class TicketWorkflowStatusBackfillService : ITransientDependency
{
    public const int BatchSize = 100;

    private readonly ITicketWorkflowRepository _workflows;
    private readonly ITicketRepository _tickets;
    private readonly IRepository<TicketEvent, Guid> _events;
    private readonly ICurrentTenant _currentTenant;
    private readonly IGuidGenerator _guidGenerator;

    public TicketWorkflowStatusBackfillService(
        ITicketWorkflowRepository workflows,
        ITicketRepository tickets,
        IRepository<TicketEvent, Guid> events,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator)
    {
        _workflows = workflows;
        _tickets = tickets;
        _events = events;
        _currentTenant = currentTenant;
        _guidGenerator = guidGenerator;
    }

    [UnitOfWork]
    public virtual async Task<int> BackfillAsync(Guid? tenantId, CancellationToken cancellationToken = default)
    {
        using (_currentTenant.Change(tenantId))
        {
            var template = await EnsureTemplateAsync(tenantId, cancellationToken);
            var projectDefaults = await LoadProjectDefaultsAsync(tenantId, cancellationToken);
            var updated = 0;

            while (true)
            {
                var batch = await _tickets.GetUnassignedWorkflowStatusAsync(tenantId, BatchSize, cancellationToken);
                if (batch.Count == 0)
                {
                    break;
                }

                var ids = batch.Select(ticket => ticket.Id).ToList();
                var events = await _events.GetListAsync(
                    timelineEvent => ids.Contains(timelineEvent.TicketId),
                    cancellationToken: cancellationToken);
                var progressed = false;

                foreach (var ticket in batch)
                {
                    if (ticket.TenantId != tenantId)
                    {
                        continue;
                    }

                    var workflow = ticket.ProjectId is Guid projectId && projectDefaults.TryGetValue(projectId, out var projectWorkflow)
                        ? projectWorkflow
                        : template;
                    var status = TicketWorkflowStatusBackfill.Resolve(ticket, events, workflow);
                    if (await _tickets.AssignWorkflowStatusIfEmptyAsync(ticket.Id, status.Id, cancellationToken))
                    {
                        progressed = true;
                        updated++;
                    }
                }

                if (!progressed)
                {
                    break;
                }
            }

            updated += await RemapCancelledAsync(tenantId, template, projectDefaults, cancellationToken);
            return updated;
        }
    }

    private async Task<int> RemapCancelledAsync(
        Guid? tenantId,
        TicketWorkflow template,
        IReadOnlyDictionary<Guid, TicketWorkflow> projectDefaults,
        CancellationToken cancellationToken)
    {
        var moved = 0;
        foreach (var status in template.Statuses.Where(item => item.IsCancelled))
        {
            var projectIds = projectDefaults
                .Where(pair => CancelledWorkflowStatusRemap.Target(status, pair.Value) != null)
                .Select(pair => pair.Key)
                .ToList();
            while (projectIds.Count > 0)
            {
                var batch = await _tickets.GetByWorkflowStatusAsync(
                    tenantId,
                    status.Id,
                    projectIds,
                    BatchSize,
                    cancellationToken);
                if (batch.Count == 0)
                {
                    break;
                }

                var progressed = false;
                foreach (var ticket in batch)
                {
                    if (ticket.ProjectId is not Guid projectId
                        || !projectDefaults.TryGetValue(projectId, out var projectWorkflow))
                    {
                        continue;
                    }

                    var target = CancelledWorkflowStatusRemap.Target(status, projectWorkflow);
                    if (target is not Guid targetId)
                    {
                        continue;
                    }

                    if (await _tickets.ReplaceWorkflowStatusAsync(ticket.Id, status.Id, targetId, cancellationToken))
                    {
                        progressed = true;
                        moved++;
                    }
                }

                if (!progressed)
                {
                    break;
                }
            }
        }

        return moved;
    }

    private async Task<TicketWorkflow> EnsureTemplateAsync(Guid? tenantId, CancellationToken cancellationToken)
    {
        var template = await _workflows.FindDefaultTemplateAsync(cancellationToken);
        if (template != null)
        {
            return template;
        }

        template = DefaultServiceWorkflowFactory.Create(tenantId, () => _guidGenerator.Create());
        await _workflows.InsertAsync(template, autoSave: true, cancellationToken: cancellationToken);
        return template;
    }

    private async Task<Dictionary<Guid, TicketWorkflow>> LoadProjectDefaultsAsync(Guid? tenantId, CancellationToken cancellationToken)
    {
        var workflows = await _workflows.GetListWithDetailsAsync(cancellationToken);
        var projectDefaults = new Dictionary<Guid, TicketWorkflow>();
        foreach (var workflow in workflows)
        {
            if (workflow.TenantId != tenantId || workflow.ProjectId is not Guid projectId || !workflow.IsDefault)
            {
                continue;
            }

            projectDefaults[projectId] = workflow;
        }

        return projectDefaults;
    }
}
