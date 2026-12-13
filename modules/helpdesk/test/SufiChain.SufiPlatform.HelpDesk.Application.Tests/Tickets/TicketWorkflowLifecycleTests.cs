using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketWorkflowLifecycleTests
{
    [Fact]
    public void Waiting_pauses_sla_and_resume_clears_the_pause()
    {
        var ticket = NewTicket();
        var now = new DateTime(2026, 12, 3, 8, 0, 0, DateTimeKind.Utc);
        ticket.Assign(Guid.NewGuid(), null, now);
        ticket.Start(now);
        var waiting = ticket.RequireWorkflow().RequireByKey(TicketWorkflowStatusKeys.WaitingCustomer);

        ticket.MarkWaiting(waiting.Id, now);

        ticket.IsWaiting.ShouldBeTrue();
        ticket.SlaPausedSinceAt.ShouldNotBeNull();
        ticket.Resume(now);
        ticket.RequireStatus().Key.ShouldBe(TicketWorkflowStatusKeys.InProgress);
        ticket.SlaPausedSinceAt.ShouldBeNull();
    }

    [Fact]
    public void Resolve_stops_sla_and_close_is_final_without_clearing_resolved_at()
    {
        var ticket = NewTicket();
        var now = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
        ticket.Assign(Guid.NewGuid(), null, now);
        ticket.Start(now);
        ticket.Resolve("done", Guid.NewGuid(), now);
        var resolvedAt = ticket.ResolvedAt;

        ticket.RequireStatus().StopsSla.ShouldBeTrue();
        ticket.Close(now);

        ticket.IsTerminal.ShouldBeTrue();
        ticket.ResolvedAt.ShouldBe(resolvedAt);
        ticket.ClosedAt.ShouldBe(now);
        Should.Throw<BusinessException>(() => ticket.Reopen(now)).Code.ShouldBe(TicketingErrorCodes.TicketAlreadyClosed);
    }

    [Fact]
    public void Reopen_from_resolved_returns_to_in_progress_and_records_history()
    {
        var ticket = NewTicket();
        var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        ticket.Assign(Guid.NewGuid(), null, now);
        ticket.Start(now);
        ticket.Resolve("done", Guid.NewGuid(), now);
        ticket.Reopen(now);

        ticket.RequireStatus().Key.ShouldBe(TicketWorkflowStatusKeys.InProgress);
        ticket.ResolvedAt.ShouldBeNull();
        ticket.PendingStatusHistory.ShouldContain(item => item.ToStatusId == ticket.WorkflowStatusId);
    }

    [Fact]
    public void A_transition_with_a_required_permission_is_denied_when_the_grant_is_missing()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var custom = workflow.AddStatus(new TicketWorkflowStatus(
            Guid.NewGuid(), null, workflow.Id, "custom", 8, "#000000", false, false, false, false, false, true, null));
        workflow.AddTransition(new TicketWorkflowTransition(
            Guid.NewGuid(), null, workflow.Id, workflow.InitialStatus.Id, custom.Id, "Special", "SufiHelpDesk.Ticketing.ManageWorkflows"));
        var ticket = NewTicket(workflow);

        var error = Should.Throw<BusinessException>(() => ticket.TransitionTo(custom.Id, DateTime.UtcNow, null, new HashSet<string>()));
        error.Code.ShouldBe(TicketingErrorCodes.WorkflowTransitionDenied);
    }

    private static Ticket NewTicket(TicketWorkflow? workflow = null) => new(
        Guid.NewGuid(),
        "T-13",
        "Lifecycle",
        "Default workflow still matches the old guards",
        TicketPriority.Normal,
        Guid.NewGuid(),
        "qa@offline.test",
        null,
        workflow ?? DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
}
