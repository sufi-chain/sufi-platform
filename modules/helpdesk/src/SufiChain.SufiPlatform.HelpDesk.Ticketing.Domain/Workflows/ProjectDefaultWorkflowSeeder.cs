using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Idempotent per-project default workflow. Copies the tenant template from 13.0a
/// when one exists, otherwise builds the default service workflow.
/// L-G should call <see cref="EnsureAsync"/> instead of inserting a second project workflow.
/// </summary>
public class ProjectDefaultWorkflowSeeder : DomainService
{
    private readonly ITicketWorkflowRepository _workflows;

    public ProjectDefaultWorkflowSeeder(ITicketWorkflowRepository workflows)
    {
        _workflows = workflows;
    }

    public virtual async Task<TicketWorkflow> EnsureAsync(Guid projectId, Guid? tenantId, CancellationToken cancellationToken = default)
    {
        using (CurrentTenant.Change(tenantId))
        {
            var existing = await _workflows.FindDefaultForProjectAsync(projectId, cancellationToken);
            if (existing != null)
            {
                return existing;
            }

            var template = await _workflows.FindDefaultTemplateAsync(cancellationToken);
            var workflow = template == null || template.Statuses.Count == 0
                ? DefaultServiceWorkflowFactory.Create(tenantId, () => GuidGenerator.Create(), projectId)
                : TicketWorkflowProjectSeeder.CopyForProject(
                    template,
                    tenantId,
                    projectId,
                    () => GuidGenerator.Create());
            await _workflows.InsertAsync(workflow, autoSave: true, cancellationToken: cancellationToken);
            return workflow;
        }
    }
}
