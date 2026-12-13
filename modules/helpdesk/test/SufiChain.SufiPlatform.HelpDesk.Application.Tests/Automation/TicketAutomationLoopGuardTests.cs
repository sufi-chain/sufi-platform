using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationLoopGuardTests
{
    public TicketAutomationLoopGuardTests()
    {
        TicketAutomationLoopGuard.Reset();
    }

    [Fact]
    public void Same_Rule_On_Same_Ticket_Runs_Once_Per_Chain()
    {
        var ruleId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        var first = TicketAutomationLoopGuard.TryEnter(ruleId, ticketId);
        first.Allowed.ShouldBeTrue();

        var second = TicketAutomationLoopGuard.TryEnter(ruleId, ticketId);
        second.Allowed.ShouldBeFalse();
        second.Reason.ShouldBe("repeat");

        TicketAutomationLoopGuard.Exit(first.Previous);
        var again = TicketAutomationLoopGuard.TryEnter(ruleId, ticketId);
        again.Allowed.ShouldBeTrue();
        TicketAutomationLoopGuard.Exit(again.Previous);
    }

    [Fact]
    public void Depth_Stops_At_Max()
    {
        var ticketId = Guid.NewGuid();
        var leases = new List<TicketAutomationLease>();
        for (var i = 0; i < TicketAutomationLoopGuard.MaxDepth; i++)
        {
            var lease = TicketAutomationLoopGuard.TryEnter(Guid.NewGuid(), ticketId);
            lease.Allowed.ShouldBeTrue();
            leases.Add(lease);
        }

        var blocked = TicketAutomationLoopGuard.TryEnter(Guid.NewGuid(), ticketId);
        blocked.Allowed.ShouldBeFalse();
        blocked.Reason.ShouldBe("depth");

        for (var i = leases.Count - 1; i >= 0; i--)
        {
            TicketAutomationLoopGuard.Exit(leases[i].Previous);
        }
    }
}
