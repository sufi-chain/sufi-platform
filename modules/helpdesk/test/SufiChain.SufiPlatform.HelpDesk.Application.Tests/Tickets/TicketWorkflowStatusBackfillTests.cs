using System.Reflection;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketWorkflowStatusBackfillTests
{
    [Fact]
    public void Empty_ticket_with_only_a_created_event_uses_the_initial_status()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = NewTicket(workflow);

        var status = TicketWorkflowStatusBackfill.Resolve(ticket, ticket.Events, workflow);

        status.Key.ShouldBe(TicketWorkflowStatusKeys.New);
        status.Id.ShouldBe(workflow.InitialStatus.Id);
    }

    [Fact]
    public void Newest_closed_event_wins_over_an_older_resolved_event()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = NewTicket(workflow);
        var now = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
        ticket.Assign(Guid.NewGuid(), null, now);
        ticket.Start(now.AddMinutes(1));
        ticket.Resolve("done", Guid.NewGuid(), now.AddMinutes(2));
        ticket.AddEvent(TicketEventType.Closed, now.AddMinutes(3));

        var status = TicketWorkflowStatusBackfill.Resolve(ticket, ticket.Events, workflow);

        status.Key.ShouldBe(TicketWorkflowStatusKeys.Closed);
    }

    [Fact]
    public void A_status_id_already_on_the_timeline_is_reused()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = NewTicket(workflow);
        var assigned = workflow.RequireByKey(TicketWorkflowStatusKeys.Assigned);
        var timeline = ticket.AddEvent(TicketEventType.StatusChanged, DateTime.UtcNow);
        timeline.SetStatusIds(workflow.InitialStatus.Id, assigned.Id);

        var status = TicketWorkflowStatusBackfill.Resolve(ticket, new[] { timeline }, workflow);

        status.Id.ShouldBe(assigned.Id);
    }

    [Fact]
    public void Paused_sla_maps_to_waiting_for_the_customer_when_no_event_says_otherwise()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = NewTicket(workflow);
        var now = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
        ticket.Assign(Guid.NewGuid(), null, now);
        ticket.PauseSla(now.AddMinutes(5));

        var status = TicketWorkflowStatusBackfill.Resolve(ticket, Array.Empty<TicketEvent>(), workflow);

        status.Key.ShouldBe(TicketWorkflowStatusKeys.WaitingCustomer);
    }

    [Fact]
    public void An_assignee_without_a_later_signal_maps_to_assigned()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = NewTicket(workflow);
        ticket.Assign(Guid.NewGuid(), null, DateTime.UtcNow);

        var status = TicketWorkflowStatusBackfill.Resolve(ticket, Array.Empty<TicketEvent>(), workflow);

        status.Key.ShouldBe(TicketWorkflowStatusKeys.Assigned);
    }

    [Fact]
    public void ClosedAt_is_used_when_the_timeline_was_not_kept()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = NewTicket(workflow);
        var now = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
        ticket.Assign(Guid.NewGuid(), null, now);
        ticket.Start(now.AddMinutes(1));
        ticket.Resolve("done", Guid.NewGuid(), now.AddMinutes(2));
        ticket.Close(now.AddMinutes(3));

        var status = TicketWorkflowStatusBackfill.Resolve(ticket, Array.Empty<TicketEvent>(), workflow);

        status.Key.ShouldBe(TicketWorkflowStatusKeys.Closed);
        ticket.PendingStatusHistory.ShouldNotBeEmpty();
    }

    [Fact]
    public void Cancelled_event_beats_a_closed_timestamp()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = NewTicket(workflow);
        var now = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
        ticket.Assign(Guid.NewGuid(), null, now);
        ticket.Start(now.AddMinutes(1));
        ticket.Resolve("done", Guid.NewGuid(), now.AddMinutes(2));
        ticket.Close(now.AddMinutes(3));
        Set(ticket, nameof(Ticket.ClosedAt), now.AddMinutes(3));
        var cancelled = ticket.AddEvent(TicketEventType.Cancelled, now.AddMinutes(4));

        var status = TicketWorkflowStatusBackfill.Resolve(ticket, new[] { cancelled }, workflow);

        status.Key.ShouldBe(TicketWorkflowStatusKeys.Cancelled);
    }

    [Fact]
    public void Cancel_on_a_project_workflow_uses_that_workflow_cancelled_status()
    {
        var projectId = Guid.NewGuid();
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid, projectId, isDefault: true, name: "QA Support");
        var ticket = NewTicket(workflow);
        ticket.Cancel(DateTime.UtcNow);

        ticket.WorkflowStatusId.ShouldBe(workflow.RequireByKey(TicketWorkflowStatusKeys.Cancelled).Id);
    }

    [Fact]
    public void A_tenant_default_cancelled_status_remaps_onto_the_project_workflow()
    {
        var tenant = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var project = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid, Guid.NewGuid(), isDefault: true, name: "QA Support");
        var tenantCancelled = tenant.RequireByKey(TicketWorkflowStatusKeys.Cancelled);
        var projectCancelled = project.RequireByKey(TicketWorkflowStatusKeys.Cancelled);

        CancelledWorkflowStatusRemap.Target(tenantCancelled, project).ShouldBe(projectCancelled.Id);
        CancelledWorkflowStatusRemap.Target(projectCancelled, project).ShouldBeNull();
        CancelledWorkflowStatusRemap.Target(tenant.RequireByKey(TicketWorkflowStatusKeys.New), project).ShouldBeNull();
        CancelledWorkflowStatusRemap.Target(tenantCancelled, tenant).ShouldBeNull();
    }

    private static Ticket NewTicket(TicketWorkflow workflow) => new(
        Guid.NewGuid(),
        "T-" + Guid.NewGuid().ToString("N")[..8],
        "Backfill",
        "Empty status repair",
        TicketPriority.Normal,
        Guid.NewGuid(),
        "qa@offline.test",
        null,
        workflow);

    private static void Set(Ticket ticket, string propertyName, object? value)
    {
        typeof(Ticket).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(ticket, value);
    }
}
