using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class HelpDeskBudgetMathTests
{
    private static readonly DateTime Day = new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid ProjectId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid RoleId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid EpicA = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid EpicB = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public void Person_rate_overrides_role_rate_including_currency()
    {
        var ledger = Ledger(
            budgets:
            [
                Budget(100, 1000m, HelpDeskBudgetCurrency.Usd, null),
                Budget(101, 500_000m, HelpDeskBudgetCurrency.Irr, null)
            ],
            roleRates: [RoleRate(1, 100m, HelpDeskBudgetCurrency.Usd)],
            personRates: [PersonRate(2, 10m, HelpDeskBudgetCurrency.Irr)],
            logs: [Log(2m, Day, epicId: EpicA)]);

        var report = HelpDeskBudgetMath.Build(ledger, epicId: null);
        report.Budgets.Single(row => row.Currency == HelpDeskBudgetCurrency.Usd).ActualMoney.ShouldBe(0m);
        report.Budgets.Single(row => row.Currency == HelpDeskBudgetCurrency.Irr).ActualMoney.ShouldBe(20m);
        report.Currencies.ShouldHaveSingleItem().Currency.ShouldBe(HelpDeskBudgetCurrency.Irr);
        HelpDeskBudgetMath.ResolveRate(UserId, [RoleId], Day, ledger.PersonRates, ledger.RoleRates)!
            .FromPerson.ShouldBeTrue();
    }

    [Fact]
    public void Latest_covering_rate_wins_and_the_window_is_inclusive()
    {
        var earlier = PersonRate(1, 5m, HelpDeskBudgetCurrency.Usd, Day.AddDays(-2), Day);
        var later = PersonRate(3, 8m, HelpDeskBudgetCurrency.Usd, Day, Day);
        var future = PersonRate(4, 50m, HelpDeskBudgetCurrency.Usd, Day.AddDays(1), null);
        var resolved = HelpDeskBudgetMath.ResolveRate(UserId, [], Day, [earlier, later, future], []);
        resolved!.HourlyAmount.ShouldBe(8m);
        HelpDeskBudgetMath.ResolveRate(UserId, [], Day.AddTicks(-1), [later], []).ShouldBeNull();
        HelpDeskBudgetMath.ResolveRate(UserId, [], Day, [later], []).ShouldNotBeNull();
    }

    [Fact]
    public void Manual_cost_and_logged_hours_add_only_in_the_budget_currency()
    {
        var ledger = Ledger(
            budgets: [Budget(1, 100m, HelpDeskBudgetCurrency.Usd, 5m)],
            roleRates: [RoleRate(1, 20m, HelpDeskBudgetCurrency.Usd)],
            logs: [Log(2m, Day)],
            manuals:
            [
                Manual(30m, HelpDeskBudgetCurrency.Usd, Day),
                Manual(9_000m, HelpDeskBudgetCurrency.Irr, Day)
            ]);

        var row = HelpDeskBudgetMath.Build(ledger, null).Budgets.Single();
        row.ActualMoney.ShouldBe(70m);
        row.ActualHours.ShouldBe(2m);
        row.IsOverBudget.ShouldBeFalse();
    }

    [Fact]
    public void Forecast_is_actual_plus_remaining_times_effective_rate()
    {
        var ledger = Ledger(
            budgets: [Budget(1, 100m, HelpDeskBudgetCurrency.Usd, 10m)],
            roleRates: [RoleRate(1, 25m, HelpDeskBudgetCurrency.Usd)],
            logs: [Log(2m, Day, epicId: EpicA)],
            remaining: [Remaining(4m, Day, epicId: EpicA)]);

        var row = HelpDeskBudgetMath.Build(ledger, null).Budgets.Single();
        row.ActualMoney.ShouldBe(50m);
        row.ForecastMoney.ShouldBe(150m);
        row.ActualHours.ShouldBe(2m);
        row.ForecastHours.ShouldBe(6m);
        row.IsOverBudget.ShouldBeFalse();
        row.IsForecastOver.ShouldBeTrue();
    }

    [Fact]
    public void Unrated_remaining_hours_raise_the_hour_forecast_only()
    {
        var ledger = Ledger(
            budgets: [Budget(1, null, null, 3m)],
            remaining: [Remaining(2m, Day)]);
        var row = HelpDeskBudgetMath.Build(ledger, null).Budgets.Single();
        row.ForecastHours.ShouldBe(2m);
        row.ForecastMoney.ShouldBe(0m);
        row.IsForecastOver.ShouldBeFalse();
    }

    [Fact]
    public void Over_budget_uses_actual_and_notifies_the_threshold_once_per_crossing()
    {
        var budget = Budget(1, 40m, HelpDeskBudgetCurrency.Usd, null);
        var over = Ledger(budgets: [budget], roleRates: [RoleRate(1, 20m, HelpDeskBudgetCurrency.Usd)], logs: [Log(2m, Day)]);
        var row = HelpDeskBudgetMath.Build(over, null).Budgets.Single();
        row.IsOverBudget.ShouldBeTrue();
        row.ActualMoney.ShouldBe(40m);

        budget.MarkOverBudgetNotified();
        budget.OverBudgetNotified.ShouldBeTrue();
        budget.ClearOverBudgetNotified();
        budget.OverBudgetNotified.ShouldBeFalse();
    }

    [Fact]
    public void Block_stays_off_until_the_setting_is_on_and_an_already_over_budget_covers_the_log()
    {
        var projectBudget = Budget(1, 10m, HelpDeskBudgetCurrency.Usd, null);
        var epicBudget = Budget(2, 10m, HelpDeskBudgetCurrency.Usd, null, EpicA);
        var ledger = Ledger(
            budgets: [projectBudget, epicBudget],
            roleRates: [RoleRate(1, 20m, HelpDeskBudgetCurrency.Usd)],
            logs: [Log(1m, Day, epicId: EpicA)]);

        HelpDeskBudgetMath.ResolveBlock([], ProjectId, null).ShouldBeFalse();
        HelpDeskBudgetMath.BlocksWorkLog(false, ledger, Log(1m, Day, epicId: EpicB)).ShouldBeFalse();
        HelpDeskBudgetMath.BlocksWorkLog(true, ledger, Log(0m, Day, epicId: EpicA)).ShouldBeFalse();
        HelpDeskBudgetMath.BlocksWorkLog(true, ledger, Log(1m, Day, epicId: EpicB)).ShouldBeTrue();

        var epicOnly = Ledger(
            budgets: [epicBudget],
            roleRates: [RoleRate(1, 20m, HelpDeskBudgetCurrency.Usd)],
            logs: [Log(1m, Day, epicId: EpicA)]);
        HelpDeskBudgetMath.BlocksWorkLog(true, epicOnly, Log(1m, Day, epicId: EpicB)).ShouldBeFalse();
        HelpDeskBudgetMath.BlocksWorkLog(true, epicOnly, Log(1m, Day, epicId: EpicA, ticketId: EpicA)).ShouldBeTrue();

        var under = Ledger(
            budgets: [Budget(3, 100m, HelpDeskBudgetCurrency.Usd, null)],
            roleRates: [RoleRate(1, 20m, HelpDeskBudgetCurrency.Usd)],
            logs: [Log(1m, Day)]);
        HelpDeskBudgetMath.BlocksWorkLog(true, under, Log(10m, Day)).ShouldBeFalse();
    }

    [Fact]
    public void Epic_report_keeps_other_epics_out_and_csv_lists_each_currency()
    {
        var ledger = Ledger(
            budgets:
            [
                Budget(1, 10m, HelpDeskBudgetCurrency.Usd, 1m, EpicA),
                Budget(2, 10m, HelpDeskBudgetCurrency.Irr, null, EpicB)
            ],
            manuals:
            [
                Manual(4m, HelpDeskBudgetCurrency.Usd, Day, EpicA),
                Manual(7m, HelpDeskBudgetCurrency.Irr, Day, EpicB)
            ]);

        var epic = HelpDeskBudgetMath.Build(ledger, EpicA);
        epic.Budgets.ShouldHaveSingleItem().Currency.ShouldBe(HelpDeskBudgetCurrency.Usd);
        epic.Currencies.ShouldHaveSingleItem().Actual.ShouldBe(4m);

        var csv = HelpDeskBudgetMath.Build(ledger, null).ToCsv();
        csv.ShouldContain("Currency,,Usd,,4,4");
        csv.ShouldContain("Currency,,Irr,,7,7");
        csv.ShouldContain("PlannedMoney,ActualMoney,ForecastMoney");
    }

    [Fact]
    public void Project_scope_includes_every_epic_and_a_budget_must_have_money_or_hours()
    {
        var ledger = Ledger(
            budgets: [Budget(1, null, null, 8m)],
            logs: [Log(3m, Day, epicId: EpicA), Log(1m, Day, epicId: EpicB)]);
        HelpDeskBudgetMath.Build(ledger, null).Budgets.Single().ActualHours.ShouldBe(4m);

        Should.Throw<BusinessException>(() => Budget(1, null, null, null))
            .Code.ShouldBe(TicketingErrorCodes.BudgetNeedsMoneyOrHours);
        Should.Throw<BusinessException>(() => Budget(1, 0m, HelpDeskBudgetCurrency.Usd, null))
            .Code.ShouldBe(TicketingErrorCodes.BudgetAmountInvalid);
        Should.Throw<BusinessException>(() => Budget(1, 10m, null, null))
            .Code.ShouldBe(TicketingErrorCodes.BudgetCurrencyRequired);
        Should.Throw<BusinessException>(() => new ProjectBudget(Guid.NewGuid(), null, Guid.Empty, null, 1m, HelpDeskBudgetCurrency.Usd, null, null, null))
            .Code.ShouldBe(TicketingErrorCodes.BudgetProjectNotFound);
        Should.Throw<BusinessException>(() => Budget(1, 10m, HelpDeskBudgetCurrency.Usd, null, periodStart: Day, periodEnd: Day.AddDays(-1)))
            .Code.ShouldBe(TicketingErrorCodes.BudgetPeriodInvalid);
        Should.Throw<BusinessException>(() => Manual(1m, HelpDeskBudgetCurrency.Usd, Day, description: " "))
            .Code.ShouldBe(TicketingErrorCodes.ManualCostDescriptionRequired);
    }

    [Fact]
    public void Board_block_falls_back_to_the_project_row()
    {
        var boardId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        var settings = new[]
        {
            new BudgetWorkLogBlockSetting(Guid.NewGuid(), null, ProjectId, null, false),
            new BudgetWorkLogBlockSetting(Guid.NewGuid(), null, ProjectId, boardId, true)
        };
        HelpDeskBudgetMath.ResolveBlock(settings, ProjectId, boardId).ShouldBeTrue();
        HelpDeskBudgetMath.ResolveBlock(settings, ProjectId, Guid.NewGuid()).ShouldBeFalse();
    }

    [Fact]
    public void Admin_notice_includes_view_all_and_managers_who_can_open_the_project()
    {
        var viewAll = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var manager = Guid.Parse("10000000-0000-0000-0000-000000000002");
        var outsider = Guid.Parse("10000000-0000-0000-0000-000000000003");
        var selected = HelpDeskBudgetAdminSelection.Select(
            [viewAll],
            [manager, outsider, viewAll],
            userId => userId == manager);
        selected.ShouldBe([viewAll, manager]);

        var grant = new HelpDeskProjectAccessGrant(Guid.NewGuid(), ProjectId, HelpDeskProjectAccessPrincipalKind.Role, RoleId);
        HelpDeskBudgetAdminSelection.HasProjectAccess(manager, [RoleId], [], [grant]).ShouldBeTrue();
        HelpDeskBudgetAdminSelection.HasProjectAccess(outsider, [], [], [grant]).ShouldBeFalse();
    }

    private static HelpDeskBudgetLedger Ledger(
        IReadOnlyList<ProjectBudget>? budgets = null,
        IReadOnlyList<RoleHourlyCostRate>? roleRates = null,
        IReadOnlyList<PersonHourlyCostRate>? personRates = null,
        IReadOnlyList<HelpDeskWorkLogSnapshot>? logs = null,
        IReadOnlyList<HelpDeskRemainingEstimateSlice>? remaining = null,
        IReadOnlyList<BudgetManualCostLine>? manuals = null) =>
        new()
        {
            ProjectId = ProjectId,
            Budgets = budgets ?? [],
            RoleRates = roleRates ?? [],
            PersonRates = personRates ?? [],
            WorkLogs = logs ?? [],
            RemainingEstimates = remaining ?? [],
            ManualCosts = manuals ?? []
        };

    private static ProjectBudget Budget(
        int id,
        decimal? money,
        HelpDeskBudgetCurrency? currency,
        decimal? hours,
        Guid? epicId = null,
        DateTime? periodStart = null,
        DateTime? periodEnd = null) =>
        new(Id(id), null, ProjectId, epicId, money, currency, hours, periodStart, periodEnd);

    private static RoleHourlyCostRate RoleRate(int id, decimal amount, HelpDeskBudgetCurrency currency) =>
        new(Id(id), null, ProjectId, RoleId, amount, currency, null, null);

    private static PersonHourlyCostRate PersonRate(
        int id,
        decimal amount,
        HelpDeskBudgetCurrency currency,
        DateTime? from = null,
        DateTime? to = null,
        Guid? rateId = null) =>
        new(rateId ?? Id(id), null, ProjectId, UserId, amount, currency, from, to);

    private static HelpDeskWorkLogSnapshot Log(decimal hours, DateTime at, Guid? epicId = null, Guid? ticketId = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            ProjectId = ProjectId,
            TicketId = ticketId,
            EpicTicketId = epicId,
            UserId = UserId,
            RoleIds = [RoleId],
            Hours = hours,
            LoggedAt = at
        };

    private static HelpDeskRemainingEstimateSlice Remaining(decimal hours, DateTime at, Guid? epicId = null) =>
        new()
        {
            EpicTicketId = epicId,
            UserId = UserId,
            RoleIds = [RoleId],
            Hours = hours,
            AsOf = at
        };

    private static BudgetManualCostLine Manual(
        decimal amount,
        HelpDeskBudgetCurrency currency,
        DateTime at,
        Guid? epicId = null,
        string description = "Travel") =>
        new(Guid.NewGuid(), null, ProjectId, epicId, at, amount, currency, description);

    private static Guid Id(int value) =>
        Guid.Parse($"00000000-0000-0000-0000-{value:000000000000}");

    [Fact]
    public void Epic_index_maps_the_epic_and_its_children()
    {
        var child = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        var map = HelpDeskBudgetEpicIndex.ByTicket(
        [
            new TicketEpicMembership
            {
                EpicTicketId = EpicA,
                ChildTicketIds = [child, Guid.Empty]
            },
            new TicketEpicMembership
            {
                EpicTicketId = Guid.Empty,
                ChildTicketIds = [EpicB]
            }
        ]);

        map[EpicA].ShouldBe(EpicA);
        map[child].ShouldBe(EpicA);
        map.ContainsKey(EpicB).ShouldBeFalse();
        map.ContainsKey(Guid.Empty).ShouldBeFalse();
    }

    [Fact]
    public void Parent_links_roll_child_work_up_to_the_nearest_epic()
    {
        var story = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var subtask = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var published = HelpDeskBudgetEpicIndex.ByTicket(
        [
            new TicketEpicMembership
            {
                EpicTicketId = EpicB,
                ChildTicketIds = [story]
            }
        ]);
        var map = HelpDeskBudgetEpicIndex.WithParents(
            published,
            [
                (EpicA, (Guid?)null, true),
                (story, EpicA, false),
                (subtask, story, false),
                (EpicB, (Guid?)null, true)
            ]);

        map[story].ShouldBe(EpicB);
        map[subtask].ShouldBe(EpicA);
        map[EpicA].ShouldBe(EpicA);
    }

    [Fact]
    public void An_edit_counts_as_an_increase_when_hours_or_the_effective_cost_go_up()
    {
        var logId = Guid.Parse("12121212-1212-1212-1212-121212121212");
        var later = Day.AddDays(1);
        var stored = new HelpDeskWorkLogSnapshot
        {
            Id = logId,
            ProjectId = ProjectId,
            EpicTicketId = EpicA,
            UserId = UserId,
            RoleIds = [RoleId],
            Hours = 2m,
            LoggedAt = Day
        };
        var ledger = Ledger(
            roleRates:
            [
                new RoleHourlyCostRate(Id(1), null, ProjectId, RoleId, 10m, HelpDeskBudgetCurrency.Usd, Day, Day),
                new RoleHourlyCostRate(Id(2), null, ProjectId, RoleId, 40m, HelpDeskBudgetCurrency.Usd, later, later)
            ],
            logs: [stored]);

        HelpDeskWorkLogSnapshot Bare(decimal hours, DateTime at) => new()
        {
            Id = logId,
            ProjectId = ProjectId,
            UserId = UserId,
            Hours = hours,
            LoggedAt = at
        };

        HelpDeskBudgetMath.EditIncreasesHoursOrCost(ledger, Bare(2m, Day), Bare(2m, later)).ShouldBeTrue();
        HelpDeskBudgetMath.EditIncreasesHoursOrCost(ledger, Bare(2m, Day), Bare(2m, Day)).ShouldBeFalse();
        HelpDeskBudgetMath.EditIncreasesHoursOrCost(ledger, Bare(2m, Day), Bare(1m, Day)).ShouldBeFalse();
        HelpDeskBudgetMath.EditIncreasesHoursOrCost(ledger, Bare(2m, Day), Bare(3m, Day)).ShouldBeTrue();
        HelpDeskBudgetMath.EditSnapshot(ledger, Bare(2m, later)).RoleIds.ShouldBe([RoleId]);
        HelpDeskBudgetMath.EditSnapshot(ledger, Bare(2m, later)).EpicTicketId.ShouldBe(EpicA);
        HelpDeskBudgetMath.LoggedCost(
                HelpDeskBudgetMath.EditSnapshot(ledger, Bare(2m, later)),
                ledger.PersonRates,
                ledger.RoleRates)
            .Money.ShouldBe(80m);
    }

    [Fact]
    public void Forecast_only_notifies_once_per_crossing_and_stays_apart_from_the_actual_overrun()
    {
        var first = HelpDeskBudgetMath.PlanAlerts(isOverBudget: false, isForecastOver: true, actualNotified: false, forecastNotified: false);
        first.NotifyForecastOnly.ShouldBeTrue();
        first.NotifyActual.ShouldBeFalse();

        var held = HelpDeskBudgetMath.PlanAlerts(isOverBudget: false, isForecastOver: true, actualNotified: false, forecastNotified: true);
        held.NotifyForecastOnly.ShouldBeFalse();
        held.ClearForecastOnly.ShouldBeFalse();

        var under = HelpDeskBudgetMath.PlanAlerts(isOverBudget: false, isForecastOver: false, actualNotified: false, forecastNotified: true);
        under.ClearForecastOnly.ShouldBeTrue();
        under.NotifyForecastOnly.ShouldBeFalse();

        var again = HelpDeskBudgetMath.PlanAlerts(isOverBudget: false, isForecastOver: true, actualNotified: false, forecastNotified: false);
        again.NotifyForecastOnly.ShouldBeTrue();

        var actual = HelpDeskBudgetMath.PlanAlerts(isOverBudget: true, isForecastOver: true, actualNotified: false, forecastNotified: true);
        actual.NotifyActual.ShouldBeTrue();
        actual.NotifyForecastOnly.ShouldBeFalse();
        actual.ClearForecastOnly.ShouldBeTrue();
        actual.ClearActual.ShouldBeFalse();
    }
}
