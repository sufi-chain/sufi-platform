using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Permissions;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class HelpDeskBudgetEditGuardTests
{
    private static readonly DateTime Day = new(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);
    private static readonly Guid ProjectId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid AdminId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task An_increasing_edit_uses_the_block_and_a_decrease_does_not()
    {
        var over = Ledger(money: 10m, loggedHours: 1m);
        var guard = Guard(over);
        var logId = over.WorkLogs[0].Id;
        var previous = Snapshot(logId, 1m, Day);
        (await Should.ThrowAsync<BusinessException>(() => guard.EnsureEditAllowedAsync(previous, Snapshot(logId, 2m, Day))))
            .Code.ShouldBe(TicketingErrorCodes.BudgetWorkLogBlocked);

        await guard.EnsureEditAllowedAsync(previous, Snapshot(logId, 0.5m, Day));
        await guard.Alerts.DidNotReceive().RefreshAsync(
            Arg.Any<HelpDeskBudgetLedger>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_higher_rate_on_the_same_hours_is_a_cost_increase()
    {
        var later = Day.AddDays(1);
        var logId = Guid.Parse("12121212-1212-1212-1212-121212121212");
        var ledger = new HelpDeskBudgetLedger
        {
            ProjectId = ProjectId,
            Budgets = [Budget(10m)],
            BlockSettings = [new BudgetWorkLogBlockSetting(Guid.NewGuid(), null, ProjectId, null, true)],
            RoleRates =
            [
                new RoleHourlyCostRate(Guid.NewGuid(), null, ProjectId, UserId, 20m, HelpDeskBudgetCurrency.Usd, Day, Day),
                new RoleHourlyCostRate(Guid.NewGuid(), null, ProjectId, UserId, 80m, HelpDeskBudgetCurrency.Usd, later, later)
            ],
            WorkLogs =
            [
                new HelpDeskWorkLogSnapshot
                {
                    Id = logId,
                    ProjectId = ProjectId,
                    UserId = UserId,
                    RoleIds = [UserId],
                    Hours = 1m,
                    LoggedAt = Day
                }
            ]
        };

        var guard = Guard(ledger);
        await Should.ThrowAsync<BusinessException>(() =>
            guard.EnsureEditAllowedAsync(Snapshot(logId, 1m, Day), Snapshot(logId, 1m, later)));
    }

    [Fact]
    public async Task An_increase_under_the_budget_still_refreshes_alerts()
    {
        var under = Ledger(money: 1000m, loggedHours: 1m);
        var guard = Guard(under);
        var logId = under.WorkLogs[0].Id;
        await guard.EnsureEditAllowedAsync(Snapshot(logId, 1m, Day), Snapshot(logId, 2m, Day));
        await guard.Alerts.Received(1).RefreshAsync(under, Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Forecast_only_overrun_notifies_project_admins_once_per_crossing()
    {
        var projectId = Guid.NewGuid();
        var budget = new ProjectBudget(Guid.NewGuid(), null, projectId, null, null, null, 10m, null, null);
        var ledger = new HelpDeskBudgetLedger
        {
            ProjectId = projectId,
            Budgets = [budget],
            WorkLogs = [new HelpDeskWorkLogSnapshot { ProjectId = projectId, UserId = UserId, Hours = 2m, LoggedAt = Day }],
            RemainingEstimates = [new HelpDeskRemainingEstimateSlice { Hours = 9m, AsOf = Day }]
        };
        var publisher = new RecordingPublisher();
        var service = Alerts(budget, publisher);

        await service.RefreshAsync(ledger, "Desk");
        await service.RefreshAsync(ledger, "Desk");
        publisher.Categories.ShouldBe(["BudgetForecastOver"]);
        budget.ForecastOverNotified.ShouldBeTrue();
        budget.OverBudgetNotified.ShouldBeFalse();

        ledger = new HelpDeskBudgetLedger
        {
            ProjectId = projectId,
            Budgets = [budget],
            WorkLogs = [new HelpDeskWorkLogSnapshot { ProjectId = projectId, UserId = UserId, Hours = 2m, LoggedAt = Day }]
        };
        await service.RefreshAsync(ledger, "Desk");
        budget.ForecastOverNotified.ShouldBeFalse();
        publisher.Categories.ShouldBe(["BudgetForecastOver"]);

        ledger = new HelpDeskBudgetLedger
        {
            ProjectId = projectId,
            Budgets = [budget],
            WorkLogs = [new HelpDeskWorkLogSnapshot { ProjectId = projectId, UserId = UserId, Hours = 2m, LoggedAt = Day }],
            RemainingEstimates = [new HelpDeskRemainingEstimateSlice { Hours = 9m, AsOf = Day }]
        };
        await service.RefreshAsync(ledger, "Desk");
        publisher.Categories.ShouldBe(["BudgetForecastOver", "BudgetForecastOver"]);

        ledger = new HelpDeskBudgetLedger
        {
            ProjectId = projectId,
            Budgets = [budget],
            WorkLogs = [new HelpDeskWorkLogSnapshot { ProjectId = projectId, UserId = UserId, Hours = 10m, LoggedAt = Day }]
        };
        await service.RefreshAsync(ledger, "Desk");
        publisher.Categories.ShouldBe(["BudgetForecastOver", "BudgetForecastOver", "BudgetOver"]);
        budget.OverBudgetNotified.ShouldBeTrue();
        budget.ForecastOverNotified.ShouldBeFalse();
    }

    [Fact]
    public async Task Work_log_update_guards_an_increase_and_delete_stays_open()
    {
        var projectId = Guid.NewGuid();
        var ticket = new Ticket(
            Guid.NewGuid(),
            "T-13",
            "Time",
            "Minutes stay on the ticket",
            TicketPriority.Normal,
            Guid.NewGuid(),
            "qa@offline.test",
            null,
            DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid),
            projectId);
        var log = new TicketWorkLog(Guid.NewGuid(), null, ticket.Id, UserId, Day, 60, "note");
        var logs = Substitute.For<IRepository<TicketWorkLog, Guid>>();
        logs.FindAsync(log.Id, true, Arg.Any<CancellationToken>()).Returns(log);
        logs.UpdateAsync(Arg.Any<TicketWorkLog>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<TicketWorkLog>());
        logs.DeleteAsync(Arg.Any<TicketWorkLog>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var tickets = Substitute.For<ITicketRepository>();
        tickets.FindAsync(ticket.Id, true, Arg.Any<CancellationToken>()).Returns(ticket);
        tickets.UpdateAsync(Arg.Any<Ticket>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Ticket>());

        var guard = Substitute.For<IHelpDeskBudgetWorkLogGuard>();
        guard.EnsureEditAllowedAsync(
                Arg.Any<HelpDeskWorkLogSnapshot>(),
                Arg.Is<HelpDeskWorkLogSnapshot>(row => row.Hours > 1m),
                Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new BusinessException(TicketingErrorCodes.BudgetWorkLogBlocked));

        var app = new EditableWorkLogs(logs, tickets, guard)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(new ServiceCollection().BuildServiceProvider())
        };

        await Should.ThrowAsync<BusinessException>(() => app.UpdateAsync(log.Id, new UpdateTicketWorkLogInput
        {
            WorkDate = Day,
            Minutes = 120,
            Note = "more"
        }));
        log.Minutes.ShouldBe(60);
        await logs.DidNotReceive().UpdateAsync(Arg.Any<TicketWorkLog>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());

        await app.UpdateAsync(log.Id, new UpdateTicketWorkLogInput
        {
            WorkDate = Day,
            Minutes = 30,
            Note = "less"
        });
        log.Minutes.ShouldBe(30);
        await guard.Received(1).EnsureEditAllowedAsync(
            Arg.Is<HelpDeskWorkLogSnapshot>(row => row.Hours == 1m),
            Arg.Is<HelpDeskWorkLogSnapshot>(row => row.Hours == 0.5m),
            Arg.Any<CancellationToken>());

        guard.ClearReceivedCalls();
        await app.DeleteAsync(log.Id);
        await guard.DidNotReceive().EnsureAllowedAsync(Arg.Any<HelpDeskWorkLogSnapshot>(), Arg.Any<CancellationToken>());
        await guard.DidNotReceive().EnsureEditAllowedAsync(
            Arg.Any<HelpDeskWorkLogSnapshot>(),
            Arg.Any<HelpDeskWorkLogSnapshot>(),
            Arg.Any<CancellationToken>());
        await logs.Received(1).DeleteAsync(log, true, Arg.Any<CancellationToken>());
    }

    private static GuardHarness Guard(HelpDeskBudgetLedger ledger)
    {
        var loader = Substitute.For<HelpDeskBudgetLedgerLoader>(
            Substitute.For<IRepository<ProjectBudget, Guid>>(),
            Substitute.For<IRepository<BudgetWorkLogBlockSetting, Guid>>(),
            Substitute.For<IRepository<RoleHourlyCostRate, Guid>>(),
            Substitute.For<IRepository<PersonHourlyCostRate, Guid>>(),
            Substitute.For<IRepository<BudgetManualCostLine, Guid>>(),
            Substitute.For<IHelpDeskWorkLogQuery>(),
            Substitute.For<IHelpDeskRemainingEstimateQuery>());
        loader.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ledger);

        var alerts = Substitute.For<HelpDeskBudgetAlertService>(
            Substitute.For<IRepository<ProjectBudget, Guid>>(),
            Admins(),
            new ServiceCollection().BuildServiceProvider(),
            Substitute.For<IStringLocalizer<TicketingResource>>(),
            NullLogger<HelpDeskBudgetAlertService>.Instance);
        alerts.RefreshAsync(Arg.Any<HelpDeskBudgetLedger>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var features = Substitute.For<IFeatureChecker>();
        features.GetOrNullAsync(Arg.Any<string>()).Returns("true");
        features.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing).Returns(true);

        var guard = new HelpDeskBudgetWorkLogGuard(
            loader,
            alerts,
            Substitute.For<IHelpDeskProjectRepository>(),
            features);
        return new GuardHarness(guard, alerts);
    }

    private static HelpDeskBudgetAlertService Alerts(ProjectBudget budget, RecordingPublisher publisher)
    {
        var budgets = Substitute.For<IRepository<ProjectBudget, Guid>>();
        budgets.UpdateAsync(Arg.Any<ProjectBudget>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<ProjectBudget>());
        var admins = Admins();
        admins.ListAsync(budget.ProjectId, Arg.Any<CancellationToken>()).Returns(new List<Guid> { AdminId });
        var services = new ServiceCollection();
        services.AddSingleton<INotificationPublisher>(publisher);
        var localizer = Substitute.For<IStringLocalizer<TicketingResource>>();
        localizer[Arg.Any<string>(), Arg.Any<object[]>()]
            .Returns(call => new LocalizedString(call.ArgAt<string>(0), call.ArgAt<string>(0)));
        return new HelpDeskBudgetAlertService(
            budgets,
            admins,
            services.BuildServiceProvider(),
            localizer,
            NullLogger<HelpDeskBudgetAlertService>.Instance);
    }

    private static HelpDeskBudgetAdminDirectory Admins() =>
        Substitute.For<HelpDeskBudgetAdminDirectory>(
            Substitute.For<IPermissionGrantRepository>(),
            Substitute.For<IIdentityUserRepository>(),
            Substitute.For<IIdentityRoleRepository>(),
            Substitute.For<IHelpDeskProjectAccessGrantRepository>());

    private static HelpDeskBudgetLedger Ledger(decimal money, decimal loggedHours)
    {
        var logId = Guid.NewGuid();
        return new HelpDeskBudgetLedger
        {
            ProjectId = ProjectId,
            Budgets = [Budget(money)],
            BlockSettings = [new BudgetWorkLogBlockSetting(Guid.NewGuid(), null, ProjectId, null, true)],
            RoleRates = [new RoleHourlyCostRate(Guid.NewGuid(), null, ProjectId, UserId, 20m, HelpDeskBudgetCurrency.Usd, null, null)],
            WorkLogs =
            [
                new HelpDeskWorkLogSnapshot
                {
                    Id = logId,
                    ProjectId = ProjectId,
                    UserId = UserId,
                    RoleIds = [UserId],
                    Hours = loggedHours,
                    LoggedAt = Day
                }
            ]
        };
    }

    private static ProjectBudget Budget(decimal money) =>
        new(Guid.NewGuid(), null, ProjectId, null, money, HelpDeskBudgetCurrency.Usd, null, null, null);

    private static HelpDeskWorkLogSnapshot Snapshot(Guid id, decimal hours, DateTime at) =>
        new()
        {
            Id = id,
            ProjectId = ProjectId,
            UserId = UserId,
            Hours = hours,
            LoggedAt = at
        };

    private sealed record GuardHarness(HelpDeskBudgetWorkLogGuard Guard, HelpDeskBudgetAlertService Alerts)
    {
        public Task EnsureEditAllowedAsync(HelpDeskWorkLogSnapshot previous, HelpDeskWorkLogSnapshot updated) =>
            Guard.EnsureEditAllowedAsync(previous, updated);
    }

    private sealed class EditableWorkLogs : TicketWorkLogAppService
    {
        public EditableWorkLogs(
            IRepository<TicketWorkLog, Guid> logs,
            ITicketRepository tickets,
            IHelpDeskBudgetWorkLogGuard budgetGuard)
            : base(logs, tickets, budgetGuard)
        {
        }

        protected override Task RollupAsync(Ticket ticket, Guid? excludedLogId) => Task.CompletedTask;
    }

    private sealed class RecordingPublisher : INotificationPublisher
    {
        public List<string> Categories { get; } = [];

        public Task PublishAsync(InboxNotificationEto notification)
        {
            Categories.Add(notification.Category ?? string.Empty);
            return Task.CompletedTask;
        }

        public Task PublishAsync(
            string title,
            string? body,
            IEnumerable<Guid> userIds,
            InboxNotificationSeverity severity = InboxNotificationSeverity.Info,
            string? category = null,
            string? source = null,
            string? url = null,
            Dictionary<string, string>? data = null)
        {
            Categories.Add(category ?? string.Empty);
            userIds.ShouldContain(AdminId);
            severity.ShouldBe(InboxNotificationSeverity.Warning);
            return Task.CompletedTask;
        }

        public Task PublishToAllAsync(
            string title,
            string? body,
            InboxNotificationSeverity severity = InboxNotificationSeverity.Info,
            string? category = null,
            string? source = null,
            string? url = null,
            Dictionary<string, string>? data = null) =>
            Task.CompletedTask;

        public Task PublishAsync(NotificationEnvelope envelope, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
