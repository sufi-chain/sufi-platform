using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Engines;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Notifications;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class UserTicketAutomationEngineTests
{
    [Fact]
    public async Task SetPriority_Reenters_Once_Then_Loop_Guard_Stops_The_Same_Rule()
    {
        var ticket = Ticket();
        var ruleId = Guid.NewGuid();
        var rule = new TicketAutomationRule(ruleId, null, "raise", TicketAutomationTriggerKind.FieldChanged);
        rule.SetTrigger(TicketAutomationTriggerKind.FieldChanged, null, null, TicketAutomationField.Priority, null);
        rule.ReplaceActions(new[]
        {
            new TicketAutomationAction(
                Guid.NewGuid(),
                ruleId,
                0,
                TicketAutomationActionKind.SetField,
                setField: TicketAutomationField.Priority,
                setFieldValue: nameof(TicketPriority.High))
        });

        var runs = new List<TicketAutomationRuleRun>();
        var engine = Engine(ticket, rules: new[] { rule }, runs: runs);

        await engine.EvaluateAsync(new TicketAutomationSignal
        {
            TicketId = ticket.Id,
            Trigger = TicketAutomationTriggerKind.FieldChanged,
            ChangedField = TicketAutomationField.Priority,
            PreviousValue = nameof(TicketPriority.Normal),
            CurrentValue = nameof(TicketPriority.Low)
        });

        ticket.Priority.ShouldBe(TicketPriority.High);
        runs.Select(item => item.Outcome).ShouldBe(new[]
        {
            TicketAutomationRunOutcome.LoopGuarded,
            TicketAutomationRunOutcome.Succeeded
        });
    }

    [Fact]
    public async Task Assign_From_Initial_Status_Calls_Assignment_Hook()
    {
        var ticket = Ticket();
        var agentId = Guid.NewGuid();
        var ruleId = Guid.NewGuid();
        var rule = new TicketAutomationRule(ruleId, null, "assign", TicketAutomationTriggerKind.Created);
        rule.ReplaceActions(new[]
        {
            new TicketAutomationAction(Guid.NewGuid(), ruleId, 0, TicketAutomationActionKind.Assign, assigneeUserId: agentId)
        });
        var orchestrator = Substitute.For<ITicketAutomationOrchestrator>();
        orchestrator.OnAssignmentChangedAsync(Arg.Any<TicketAutomationContext>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var engine = Engine(ticket, rules: new[] { rule }, orchestrator: orchestrator);

        await engine.EvaluateAsync(new TicketAutomationSignal
        {
            TicketId = ticket.Id,
            Trigger = TicketAutomationTriggerKind.Created
        });

        ticket.AssignedAgentId.ShouldBe(agentId);
        await orchestrator.Received(1).OnAssignmentChangedAsync(
            Arg.Is<TicketAutomationContext>(context => context.TicketId == ticket.Id && context.AssignedAgentId == agentId),
            null,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Notify_Dispatches_Automation_Event_To_The_Assignee()
    {
        var ticket = Ticket();
        var assignee = Guid.NewGuid();
        ticket.Assign(assignee, null, DateTime.UtcNow, null);
        var ruleId = Guid.NewGuid();
        var rule = new TicketAutomationRule(ruleId, null, "ping", TicketAutomationTriggerKind.Created);
        rule.ReplaceActions(new[]
        {
            new TicketAutomationAction(
                Guid.NewGuid(),
                ruleId,
                0,
                TicketAutomationActionKind.Notify,
                notifyAudience: TicketAutomationNotifyAudience.Assignee,
                notifyMessage: "A rule ran.")
        });
        var notifications = Substitute.For<INotificationDispatcher>();
        notifications.DispatchAsync(Arg.Any<TicketNotificationContext>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var engine = Engine(ticket, rules: new[] { rule }, notifications: notifications);

        await engine.EvaluateAsync(new TicketAutomationSignal
        {
            TicketId = ticket.Id,
            Trigger = TicketAutomationTriggerKind.Created
        });

        await notifications.Received(1).DispatchAsync(
            Arg.Is<TicketNotificationContext>(context =>
                context.EventName == TicketingNotificationEventCatalog.Automation &&
                context.AssigneeId == assignee &&
                context.Message == "A rule ran."),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Scheduled_Run_Marks_The_Rule_And_Applies_The_Action()
    {
        var ticket = Ticket();
        var ruleId = Guid.NewGuid();
        var rule = new TicketAutomationRule(ruleId, null, "sweep", TicketAutomationTriggerKind.Scheduled);
        rule.SetTrigger(TicketAutomationTriggerKind.Scheduled, null, null, null, 60);
        rule.ReplaceActions(new[]
        {
            new TicketAutomationAction(
                Guid.NewGuid(),
                ruleId,
                0,
                TicketAutomationActionKind.SetField,
                setField: TicketAutomationField.Subject,
                setFieldValue: "Swept")
        });
        var rules = Substitute.For<ITicketAutomationRuleRepository>();
        rules.GetEnabledScheduledAsync(Arg.Any<CancellationToken>()).Returns(new List<TicketAutomationRule> { rule });
        rules.FindWithDetailsAsync(rule.Id, Arg.Any<CancellationToken>()).Returns(rule);
        rules.UpdateAsync(Arg.Any<TicketAutomationRule>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<TicketAutomationRule>());
        var now = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        var engine = Engine(ticket, rulesRepo: rules, openTickets: new List<Ticket> { ticket });

        await engine.RunScheduledAsync(now);

        ticket.Subject.ShouldBe("Swept");
        rule.LastScheduledAt.ShouldBe(now);
    }

    private static UserTicketAutomationEngine Engine(
        Ticket ticket,
        IReadOnlyList<TicketAutomationRule>? rules = null,
        ITicketAutomationRuleRepository? rulesRepo = null,
        List<TicketAutomationRuleRun>? runs = null,
        INotificationDispatcher? notifications = null,
        ITicketAutomationOrchestrator? orchestrator = null,
        List<Ticket>? openTickets = null)
    {
        rulesRepo ??= Substitute.For<ITicketAutomationRuleRepository>();
        rulesRepo.GetEnabledAsync(Arg.Any<Guid?>(), Arg.Any<TicketAutomationTriggerKind>(), Arg.Any<CancellationToken>())
            .Returns(rules?.ToList() ?? new List<TicketAutomationRule>());

        var runRepo = Substitute.For<ITicketAutomationRuleRunRepository>();
        runRepo.InsertAsync(Arg.Any<TicketAutomationRuleRun>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var run = call.Arg<TicketAutomationRuleRun>();
                runs?.Add(run);
                return run;
            });

        var tickets = Substitute.For<ITicketRepository>();
        tickets.FindAsync(ticket.Id, true, Arg.Any<CancellationToken>()).Returns(ticket);
        tickets.UpdateAsync(Arg.Any<Ticket>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Ticket>());
        tickets.GetOpenTicketsForAutomationAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(openTickets ?? new List<Ticket>());

        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing).Returns(true);
        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(_ => Guid.NewGuid());
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc));

        var engine = new UserTicketAutomationEngine(
            rulesRepo,
            runRepo,
            tickets,
            Substitute.For<ITicketWorkflowRepository>(),
            notifications ?? Substitute.For<INotificationDispatcher>(),
            features,
            guids,
            clock,
            Substitute.For<IUnitOfWorkManager>());
        if (orchestrator != null)
        {
            var services = new ServiceCollection();
            services.AddSingleton(orchestrator);
            engine.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        }

        return engine;
    }

    private static Ticket Ticket()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        return new Ticket(Guid.NewGuid(), "HD-2", "Printer jam", "The printer is stuck.", TicketPriority.Normal, Guid.NewGuid(), null, null, workflow, Guid.NewGuid());
    }
}
