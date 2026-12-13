using System.Reflection;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

public abstract class TicketWorkflowStatusBackfillPersistenceTests<TModule> : AbpIntegratedTest<TModule>
    where TModule : IAbpModule
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    [Fact]
    public async Task Seed_assigns_a_closed_event_and_writes_no_history()
    {
        var tenantId = Guid.NewGuid();
        var ticketId = await InsertEmptyTicketAsync(tenantId, projectId: null, TicketEventType.Closed);

        var updated = await BackfillAsync(tenantId);

        updated.ShouldBe(1);
        var statusId = await StatusIdAsync(tenantId, ticketId);
        var template = await TemplateAsync(tenantId);
        statusId.ShouldBe(template.RequireByKey(TicketWorkflowStatusKeys.Closed).Id);
        (await HistoryCountAsync(tenantId, ticketId)).ShouldBe(0);
        (await EventCountAsync(tenantId, ticketId)).ShouldBeGreaterThan(0);
        (await BackfillAsync(tenantId)).ShouldBe(0);
        (await StatusIdAsync(tenantId, ticketId)).ShouldBe(statusId);
        (await HistoryCountAsync(tenantId, ticketId)).ShouldBe(0);
    }

    [Fact]
    public async Task Seed_uses_the_initial_status_when_nothing_is_recoverable()
    {
        var tenantId = Guid.NewGuid();
        var ticketId = await InsertEmptyTicketAsync(tenantId, projectId: null, extraEvent: null);

        await BackfillAsync(tenantId);

        var template = await TemplateAsync(tenantId);
        (await StatusIdAsync(tenantId, ticketId)).ShouldBe(template.InitialStatus.Id);
        (await HistoryCountAsync(tenantId, ticketId)).ShouldBe(0);
    }

    [Fact]
    public async Task Seed_prefers_the_project_default_workflow()
    {
        var tenantId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        Guid projectInitialId = Guid.Empty;
        await InTenant(tenantId, async () =>
        {
            var template = DefaultServiceWorkflowFactory.Create(tenantId, Guid.NewGuid);
            var projectWorkflow = DefaultServiceWorkflowFactory.Create(tenantId, Guid.NewGuid, projectId);
            projectInitialId = projectWorkflow.InitialStatus.Id;
            projectInitialId.ShouldNotBe(template.InitialStatus.Id);
            var workflows = GetRequiredService<ITicketWorkflowRepository>();
            await workflows.InsertAsync(template, autoSave: true);
            await workflows.InsertAsync(projectWorkflow, autoSave: true);
        });
        var ticketId = await InsertEmptyTicketAsync(tenantId, projectId, extraEvent: null);

        await BackfillAsync(tenantId);

        (await StatusIdAsync(tenantId, ticketId)).ShouldBe(projectInitialId);
        (await HistoryCountAsync(tenantId, ticketId)).ShouldBe(0);
    }

    [Fact]
    public async Task Seed_does_not_touch_another_tenant_or_a_ticket_that_already_has_a_status()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var emptyId = await InsertEmptyTicketAsync(tenantA, projectId: null, extraEvent: null);
        var assignedId = await InsertAssignedTicketAsync(tenantA);
        var otherId = await InsertEmptyTicketAsync(tenantB, projectId: null, extraEvent: null);
        var assignedBefore = await StatusIdAsync(tenantA, assignedId);

        await BackfillAsync(tenantA);

        (await StatusIdAsync(tenantA, emptyId)).ShouldNotBe(Guid.Empty);
        (await StatusIdAsync(tenantA, assignedId)).ShouldBe(assignedBefore);
        (await StatusIdAsync(tenantB, otherId)).ShouldBe(Guid.Empty);
        (await HistoryCountAsync(tenantA, emptyId)).ShouldBe(0);
        (await HistoryCountAsync(tenantA, assignedId)).ShouldBe(0);
        (await HistoryCountAsync(tenantB, otherId)).ShouldBe(0);
    }

    private async Task<int> BackfillAsync(Guid tenantId)
    {
        var updated = 0;
        await InTenant(tenantId, async () =>
        {
            updated = await GetRequiredService<TicketWorkflowStatusBackfillService>().BackfillAsync(tenantId);
        });
        return updated;
    }

    private async Task<Guid> InsertEmptyTicketAsync(Guid tenantId, Guid? projectId, TicketEventType? extraEvent)
    {
        var ticketId = Guid.NewGuid();
        await InTenant(tenantId, async () =>
        {
            var workflow = DefaultServiceWorkflowFactory.Create(tenantId, Guid.NewGuid, projectId);
            var ticket = new Ticket(
                ticketId,
                "T-" + ticketId.ToString("N")[..10],
                "Empty status",
                "Left behind by the 13.0a column",
                TicketPriority.Normal,
                Guid.NewGuid(),
                "qa@offline.test",
                tenantId,
                workflow,
                projectId);
            if (extraEvent != null)
            {
                ticket.AddEvent(extraEvent.Value, DateTime.UtcNow.AddMinutes(1));
            }

            ticket.ConsumePendingStatusHistory();
            typeof(Ticket).GetProperty(nameof(Ticket.WorkflowStatusId), BindingFlags.Instance | BindingFlags.Public)!
                .SetValue(ticket, Guid.Empty);
            await GetRequiredService<ITicketRepository>().InsertAsync(ticket, autoSave: true);
        });
        return ticketId;
    }

    private async Task<Guid> InsertAssignedTicketAsync(Guid tenantId)
    {
        var ticketId = Guid.NewGuid();
        await InTenant(tenantId, async () =>
        {
            var workflow = DefaultServiceWorkflowFactory.Create(tenantId, Guid.NewGuid);
            var ticket = new Ticket(
                ticketId,
                "T-" + ticketId.ToString("N")[..10],
                "Already assigned",
                "Must stay on its status",
                TicketPriority.High,
                Guid.NewGuid(),
                "qa@offline.test",
                tenantId,
                workflow);
            ticket.ConsumePendingStatusHistory();
            await GetRequiredService<ITicketRepository>().InsertAsync(ticket, autoSave: true);
            await GetRequiredService<ITicketWorkflowRepository>().InsertAsync(workflow, autoSave: true);
        });
        return ticketId;
    }

    private async Task<Guid> StatusIdAsync(Guid tenantId, Guid ticketId)
    {
        var statusId = Guid.Empty;
        await InTenant(tenantId, async () =>
        {
            statusId = (await GetRequiredService<ITicketRepository>().GetAsync(ticketId)).WorkflowStatusId;
        });
        return statusId;
    }

    private async Task<TicketWorkflow> TemplateAsync(Guid tenantId)
    {
        TicketWorkflow template = null!;
        await InTenant(tenantId, async () =>
        {
            template = await GetRequiredService<ITicketWorkflowRepository>().FindDefaultTemplateAsync()
                ?? throw new InvalidOperationException("Default workflow was not seeded.");
        });
        return template;
    }

    private async Task<int> HistoryCountAsync(Guid tenantId, Guid ticketId)
    {
        var count = 0;
        await InTenant(tenantId, async () =>
        {
            count = await GetRequiredService<IRepository<TicketStatusHistory, Guid>>()
                .CountAsync(row => row.TicketId == ticketId);
        });
        return count;
    }

    private async Task<int> EventCountAsync(Guid tenantId, Guid ticketId)
    {
        var count = 0;
        await InTenant(tenantId, async () =>
        {
            count = await GetRequiredService<IRepository<TicketEvent, Guid>>()
                .CountAsync(row => row.TicketId == ticketId);
        });
        return count;
    }

    private async Task InTenant(Guid? tenantId, Func<Task> action)
    {
        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            using var unitOfWork = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
            await action();
            await unitOfWork.CompleteAsync();
        }
    }
}
