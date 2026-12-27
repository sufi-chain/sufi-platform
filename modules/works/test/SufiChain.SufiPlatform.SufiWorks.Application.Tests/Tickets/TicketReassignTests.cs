using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Tickets;

public class TicketReassignTests
{
    [Fact]
    public void Reassign_on_a_resolved_ticket_keeps_the_status_and_records_the_timeline()
    {
        var firstAgent = Guid.NewGuid();
        var nextAgent = Guid.NewGuid();
        var ticket = NewTicket();
        var now = DateTime.UtcNow;

        ticket.Assign(firstAgent, organizationUnitId: null, now);
        ticket.Start(now);
        ticket.Resolve("fixed", firstAgent, now);

        ticket.Reassign(nextAgent, organizationUnitId: null, now);

        ticket.RequireStatus().Key.ShouldBe(TicketWorkflowStatusKeys.Resolved);
        ticket.AssignedAgentId.ShouldBe(nextAgent);
        ticket.Events.ShouldContain(evt => evt.EventType == TicketEventType.Reassigned);
    }

    [Fact]
    public void Refer_records_the_team_change_without_changing_the_assignee()
    {
        var agent = Guid.NewGuid();
        var team = Guid.NewGuid();
        var ticket = NewTicket();
        var now = DateTime.UtcNow;
        ticket.Assign(agent, organizationUnitId: null, now);
        ticket.Start(now);

        ticket.ReferToOrganizationUnit(team, "needs billing", now);

        ticket.RequireStatus().Key.ShouldBe(TicketWorkflowStatusKeys.InProgress);
        ticket.AssignedAgentId.ShouldBe(agent);
        ticket.OrganizationUnitId.ShouldBe(team);
        ticket.Events.ShouldContain(evt => evt.EventType == TicketEventType.ReferredToOu);
    }

    [Fact]
    public void Cancelled_is_terminal_and_cannot_be_reopened_or_reassigned()
    {
        var ticket = NewTicket();
        var now = DateTime.UtcNow;
        ticket.Cancel(now);

        ticket.IsTerminal.ShouldBeTrue();
        Should.Throw<BusinessException>(() => ticket.Reopen(now)).Code.ShouldBe(TicketingErrorCodes.TicketAlreadyCancelled);
        Should.Throw<BusinessException>(() => ticket.Reassign(Guid.NewGuid(), null, now)).Code.ShouldBe(TicketingErrorCodes.TicketAlreadyCancelled);
        Should.Throw<BusinessException>(() => ticket.ReferToOrganizationUnit(Guid.NewGuid(), "later", now)).Code.ShouldBe(TicketingErrorCodes.TicketAlreadyCancelled);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    public void Assignee_changes_are_offered_until_the_ticket_is_terminal(bool isFinal, bool isCancelled, bool allowed)
    {
        TicketAssignment.CanChangeAssignee(isFinal, isCancelled).ShouldBe(allowed);
    }

    private static Ticket NewTicket() => new(
        Guid.NewGuid(),
        "T-67",
        "Reassign",
        "Needs another agent",
        TicketPriority.Normal,
        requesterUserId: Guid.NewGuid(),
        requesterContact: "qa@offline.test",
        tenantId: null,
        workflow: DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
}
