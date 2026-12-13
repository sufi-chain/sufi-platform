using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class TicketAutomationMatcherTests
{
    [Fact]
    public void Conditions_Match_All_And_Empty_Conditions_Match_Everything()
    {
        var ticket = Sample();
        var facts = TicketAutomationFacts.FromTicket(ticket, TicketAutomationTriggerKind.Created);
        var rule = new TicketAutomationRule(Guid.NewGuid(), null, "created", TicketAutomationTriggerKind.Created);
        TicketAutomationMatcher.ConditionsMatch(rule, facts).ShouldBeTrue();

        rule.ReplaceConditions(new[]
        {
            new TicketAutomationCondition(Guid.NewGuid(), rule.Id, 0, TicketAutomationField.Subject, TicketAutomationOperator.Contains, "printer"),
            new TicketAutomationCondition(Guid.NewGuid(), rule.Id, 1, TicketAutomationField.Priority, TicketAutomationOperator.Equals, "Normal")
        });
        TicketAutomationMatcher.ConditionsMatch(rule, facts).ShouldBeTrue();

        rule.ReplaceConditions(new[]
        {
            new TicketAutomationCondition(Guid.NewGuid(), rule.Id, 0, TicketAutomationField.Subject, TicketAutomationOperator.Contains, "missing")
        });
        TicketAutomationMatcher.ConditionsMatch(rule, facts).ShouldBeFalse();
    }

    [Fact]
    public void Transition_Filter_Requires_From_And_To_When_Set()
    {
        var ticket = Sample();
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var facts = TicketAutomationFacts.FromTicket(
            ticket,
            TicketAutomationTriggerKind.Transitioned,
            fromStatusId: from,
            toStatusId: to);
        var rule = new TicketAutomationRule(Guid.NewGuid(), null, "move", TicketAutomationTriggerKind.Transitioned);
        rule.SetTrigger(TicketAutomationTriggerKind.Transitioned, from, to, null, null);
        TicketAutomationMatcher.TriggerMatches(rule, facts).ShouldBeTrue();

        rule.SetTrigger(TicketAutomationTriggerKind.Transitioned, Guid.NewGuid(), to, null, null);
        TicketAutomationMatcher.TriggerMatches(rule, facts).ShouldBeFalse();
    }

    private static Ticket Sample()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        return new Ticket(Guid.NewGuid(), "HD-1", "Printer jam", "The printer is stuck.", TicketPriority.Normal, Guid.NewGuid(), null, null, workflow);
    }
}
