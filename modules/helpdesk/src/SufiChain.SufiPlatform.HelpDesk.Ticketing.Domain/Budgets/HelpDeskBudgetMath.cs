using System.Globalization;
using System.Text;
using SufiChain.SufiPlatform.HelpDesk.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

public sealed class HelpDeskEffectiveRate
{
    public HelpDeskEffectiveRate(decimal hourlyAmount, HelpDeskBudgetCurrency currency, bool fromPerson)
    {
        HourlyAmount = hourlyAmount;
        Currency = currency;
        FromPerson = fromPerson;
    }

    public decimal HourlyAmount { get; }

    public HelpDeskBudgetCurrency Currency { get; }

    public bool FromPerson { get; }
}

public sealed class HelpDeskBudgetEvaluation
{
    public Guid BudgetId { get; init; }

    public Guid? EpicTicketId { get; init; }

    public HelpDeskBudgetCurrency? Currency { get; init; }

    public decimal? PlannedMoney { get; init; }

    public decimal ActualMoney { get; init; }

    public decimal ForecastMoney { get; init; }

    public decimal? PlannedHours { get; init; }

    public decimal ActualHours { get; init; }

    public decimal ForecastHours { get; init; }

    public bool IsOverBudget { get; init; }

    public bool IsForecastOver { get; init; }
}

public readonly struct HelpDeskLoggedCost
{
    public HelpDeskLoggedCost(decimal hours, decimal money, HelpDeskBudgetCurrency? currency)
    {
        Hours = hours;
        Money = money;
        Currency = currency;
    }

    public decimal Hours { get; }

    public decimal Money { get; }

    public HelpDeskBudgetCurrency? Currency { get; }
}

public sealed class HelpDeskBudgetAlertPlan
{
    public bool NotifyActual { get; init; }

    public bool ClearActual { get; init; }

    public bool NotifyForecastOnly { get; init; }

    public bool ClearForecastOnly { get; init; }
}

public sealed class HelpDeskCurrencyTotal
{
    public HelpDeskBudgetCurrency Currency { get; init; }

    public decimal Actual { get; init; }

    public decimal Forecast { get; init; }
}

public sealed class HelpDeskBudgetReportDocument
{
    public IReadOnlyList<HelpDeskBudgetEvaluation> Budgets { get; init; } = [];

    public decimal ActualHours { get; init; }

    public decimal ForecastHours { get; init; }

    public IReadOnlyList<HelpDeskCurrencyTotal> Currencies { get; init; } = [];

    public bool AnyOverBudget => Budgets.Any(budget => budget.IsOverBudget);

    public bool AnyForecastOver => Budgets.Any(budget => budget.IsForecastOver);

    public string ToCsv()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Scope,EpicTicketId,Currency,PlannedMoney,ActualMoney,ForecastMoney,PlannedHours,ActualHours,ForecastHours,OverBudget,ForecastOver");
        foreach (var budget in Budgets)
        {
            builder.AppendLine(string.Join(',',
                budget.EpicTicketId.HasValue ? "Epic" : "Project",
                Cell(budget.EpicTicketId?.ToString("D")),
                Cell(budget.Currency?.ToString()),
                Number(budget.PlannedMoney),
                Number(budget.ActualMoney),
                Number(budget.ForecastMoney),
                Number(budget.PlannedHours),
                Number(budget.ActualHours),
                Number(budget.ForecastHours),
                budget.IsOverBudget ? "true" : "false",
                budget.IsForecastOver ? "true" : "false"));
        }

        foreach (var currency in Currencies)
        {
            builder.AppendLine(string.Join(',',
                "Currency",
                string.Empty,
                Cell(currency.Currency.ToString()),
                string.Empty,
                Number(currency.Actual),
                Number(currency.Forecast),
                string.Empty,
                Number(ActualHours),
                Number(ForecastHours),
                string.Empty,
                string.Empty));
        }

        return builder.ToString();
    }

    private static string Number(decimal? value) =>
        value?.ToString("0.####", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Cell(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Contains('"') || text.Contains(',') || text.Contains('\n'))
        {
            return "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }

        return text;
    }
}

public static class HelpDeskBudgetMath
{
    public static HelpDeskBudgetReportDocument Build(HelpDeskBudgetLedger ledger, Guid? epicId)
    {
        var budgets = ledger.Budgets.Where(budget => MatchesReport(budget, epicId)).ToList();
        var evaluations = budgets.Select(budget => Evaluate(budget, ledger)).ToList();
        var hours = SumHours(ledger, epicId, period: null);
        var currencies = SumMoney(ledger, epicId)
            .OrderBy(row => row.Currency)
            .ToList();

        return new HelpDeskBudgetReportDocument
        {
            Budgets = evaluations,
            ActualHours = hours.Actual,
            ForecastHours = hours.Forecast,
            Currencies = currencies
        };
    }

    public static bool ResolveBlock(IEnumerable<BudgetWorkLogBlockSetting> settings, Guid projectId, Guid? boardId)
    {
        if (boardId is { } board && board != Guid.Empty)
        {
            var boardSetting = settings.FirstOrDefault(setting =>
                setting.ProjectId == projectId && setting.BoardId == board);
            if (boardSetting != null)
            {
                return boardSetting.BlockWorkLogsWhenOverBudget;
            }
        }

        return settings.FirstOrDefault(setting => setting.ProjectId == projectId && setting.BoardId == null)
            ?.BlockWorkLogsWhenOverBudget ?? false;
    }

    public static bool BlocksWorkLog(bool blockEnabled, HelpDeskBudgetLedger ledger, HelpDeskWorkLogSnapshot entry)
    {
        if (!blockEnabled || entry.Hours <= 0)
        {
            return false;
        }

        var report = Build(ledger, epicId: null);
        foreach (var budget in ledger.Budgets)
        {
            var evaluation = report.Budgets.FirstOrDefault(row => row.BudgetId == budget.Id);
            if (evaluation is not { IsOverBudget: true })
            {
                continue;
            }

            if (!budget.Covers(entry.LoggedAt))
            {
                continue;
            }

            if (!HelpDeskBudgetRules.InBudgetScope(budget.EpicTicketId, entry.EpicTicketId, entry.TicketId))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    public static HelpDeskLoggedCost LoggedCost(
        HelpDeskWorkLogSnapshot entry,
        IEnumerable<PersonHourlyCostRate> personRates,
        IEnumerable<RoleHourlyCostRate> roleRates)
    {
        var rate = ResolveRate(
            entry.UserId == Guid.Empty ? null : entry.UserId,
            entry.RoleIds,
            entry.LoggedAt,
            personRates,
            roleRates);
        if (rate == null || entry.Hours <= 0)
        {
            return new HelpDeskLoggedCost(entry.Hours, 0m, null);
        }

        return new HelpDeskLoggedCost(entry.Hours, entry.Hours * rate.HourlyAmount, rate.Currency);
    }

    public static bool IncreasesHoursOrCost(HelpDeskLoggedCost previous, HelpDeskLoggedCost updated)
    {
        if (updated.Hours > previous.Hours)
        {
            return true;
        }

        if (updated.Money <= 0m)
        {
            return false;
        }

        if (previous.Currency != updated.Currency || previous.Money <= 0m)
        {
            return true;
        }

        return updated.Money > previous.Money;
    }

    public static HelpDeskWorkLogSnapshot EditSnapshot(HelpDeskBudgetLedger ledger, HelpDeskWorkLogSnapshot values)
    {
        var stored = ledger.WorkLogs.FirstOrDefault(log => log.Id != Guid.Empty && log.Id == values.Id);
        if (stored == null)
        {
            return values;
        }

        return new HelpDeskWorkLogSnapshot
        {
            Id = values.Id != Guid.Empty ? values.Id : stored.Id,
            ProjectId = values.ProjectId != Guid.Empty ? values.ProjectId : stored.ProjectId,
            BoardId = values.BoardId ?? stored.BoardId,
            TicketId = values.TicketId ?? stored.TicketId,
            EpicTicketId = values.EpicTicketId ?? stored.EpicTicketId,
            UserId = values.UserId != Guid.Empty ? values.UserId : stored.UserId,
            RoleIds = values.RoleIds.Count > 0 ? values.RoleIds : stored.RoleIds,
            Hours = values.Hours,
            LoggedAt = values.LoggedAt
        };
    }

    public static bool EditIncreasesHoursOrCost(
        HelpDeskBudgetLedger ledger,
        HelpDeskWorkLogSnapshot previous,
        HelpDeskWorkLogSnapshot updated)
    {
        var before = LoggedCost(EditSnapshot(ledger, previous), ledger.PersonRates, ledger.RoleRates);
        var after = LoggedCost(EditSnapshot(ledger, updated), ledger.PersonRates, ledger.RoleRates);
        return IncreasesHoursOrCost(before, after);
    }

    public static HelpDeskBudgetAlertPlan PlanAlerts(
        bool isOverBudget,
        bool isForecastOver,
        bool actualNotified,
        bool forecastNotified)
    {
        var forecastOnly = isForecastOver && !isOverBudget;
        return new HelpDeskBudgetAlertPlan
        {
            NotifyActual = isOverBudget && !actualNotified,
            ClearActual = !isOverBudget && actualNotified,
            NotifyForecastOnly = forecastOnly && !forecastNotified,
            ClearForecastOnly = !forecastOnly && forecastNotified
        };
    }

    public static HelpDeskEffectiveRate? ResolveRate(
        Guid? userId,
        IReadOnlyCollection<Guid> roleIds,
        DateTime at,
        IEnumerable<PersonHourlyCostRate> personRates,
        IEnumerable<RoleHourlyCostRate> roleRates)
    {
        if (userId.HasValue)
        {
            var person = personRates
                .Where(rate => rate.UserId == userId.Value && rate.Covers(at))
                .OrderByDescending(rate => rate.EffectiveFrom ?? DateTime.MinValue)
                .ThenByDescending(rate => rate.HourlyAmount)
                .ThenBy(rate => rate.Id)
                .FirstOrDefault();
            if (person != null)
            {
                return new HelpDeskEffectiveRate(person.HourlyAmount, person.Currency, fromPerson: true);
            }
        }

        var role = roleRates
            .Where(rate => roleIds.Contains(rate.RoleId) && rate.Covers(at))
            .OrderByDescending(rate => rate.EffectiveFrom ?? DateTime.MinValue)
            .ThenByDescending(rate => rate.HourlyAmount)
            .ThenBy(rate => rate.Id)
            .FirstOrDefault();
        return role == null
            ? null
            : new HelpDeskEffectiveRate(role.HourlyAmount, role.Currency, fromPerson: false);
    }

    private static HelpDeskBudgetEvaluation Evaluate(ProjectBudget budget, HelpDeskBudgetLedger ledger)
    {
        var actualHours = 0m;
        var actualMoney = 0m;
        foreach (var log in ledger.WorkLogs)
        {
            if (!Included(budget, log.EpicTicketId, log.TicketId, log.LoggedAt) || log.Hours <= 0)
            {
                continue;
            }

            actualHours += log.Hours;
            var rate = ResolveRate(log.UserId, log.RoleIds, log.LoggedAt, ledger.PersonRates, ledger.RoleRates);
            if (rate != null && budget.Currency.HasValue && rate.Currency == budget.Currency.Value)
            {
                actualMoney += log.Hours * rate.HourlyAmount;
            }
        }

        foreach (var line in ledger.ManualCosts)
        {
            if (!Included(budget, line.EpicTicketId, entryTicketId: null, line.CostDate))
            {
                continue;
            }

            if (budget.Currency.HasValue && line.Currency == budget.Currency.Value)
            {
                actualMoney += line.Amount;
            }
        }

        var remainingHours = 0m;
        var remainingMoney = 0m;
        foreach (var slice in ledger.RemainingEstimates)
        {
            if (!Included(budget, slice.EpicTicketId, slice.TicketId, slice.AsOf) || slice.Hours <= 0)
            {
                continue;
            }

            remainingHours += slice.Hours;
            var rate = ResolveRate(slice.UserId, slice.RoleIds, slice.AsOf, ledger.PersonRates, ledger.RoleRates);
            if (rate != null && budget.Currency.HasValue && rate.Currency == budget.Currency.Value)
            {
                remainingMoney += slice.Hours * rate.HourlyAmount;
            }
        }

        var forecastHours = actualHours + remainingHours;
        var forecastMoney = actualMoney + remainingMoney;
        var moneyOver = budget.MoneyAmount.HasValue && actualMoney >= budget.MoneyAmount.Value;
        var hoursOver = budget.HourAmount.HasValue && actualHours >= budget.HourAmount.Value;
        var moneyForecastOver = budget.MoneyAmount.HasValue && forecastMoney >= budget.MoneyAmount.Value;
        var hoursForecastOver = budget.HourAmount.HasValue && forecastHours >= budget.HourAmount.Value;
        return new HelpDeskBudgetEvaluation
        {
            BudgetId = budget.Id,
            EpicTicketId = budget.EpicTicketId,
            Currency = budget.Currency,
            PlannedMoney = budget.MoneyAmount,
            ActualMoney = actualMoney,
            ForecastMoney = forecastMoney,
            PlannedHours = budget.HourAmount,
            ActualHours = actualHours,
            ForecastHours = forecastHours,
            IsOverBudget = moneyOver || hoursOver,
            IsForecastOver = moneyForecastOver || hoursForecastOver
        };
    }

    private static (decimal Actual, decimal Forecast) SumHours(HelpDeskBudgetLedger ledger, Guid? epicId, ProjectBudget? period)
    {
        var actual = ledger.WorkLogs
            .Where(log => log.Hours > 0 && Included(epicId, period, log.EpicTicketId, log.TicketId, log.LoggedAt))
            .Sum(log => log.Hours);
        var remaining = ledger.RemainingEstimates
            .Where(slice => slice.Hours > 0 && Included(epicId, period, slice.EpicTicketId, slice.TicketId, slice.AsOf))
            .Sum(slice => slice.Hours);
        return (actual, actual + remaining);
    }

    private static List<HelpDeskCurrencyTotal> SumMoney(HelpDeskBudgetLedger ledger, Guid? epicId)
    {
        var actual = new Dictionary<HelpDeskBudgetCurrency, decimal>();
        var forecast = new Dictionary<HelpDeskBudgetCurrency, decimal>();
        void Add(Dictionary<HelpDeskBudgetCurrency, decimal> target, HelpDeskBudgetCurrency currency, decimal amount)
        {
            target[currency] = target.GetValueOrDefault(currency) + amount;
        }

        foreach (var log in ledger.WorkLogs)
        {
            if (log.Hours <= 0 || !Included(epicId, period: null, log.EpicTicketId, log.TicketId, log.LoggedAt))
            {
                continue;
            }

            var rate = ResolveRate(log.UserId, log.RoleIds, log.LoggedAt, ledger.PersonRates, ledger.RoleRates);
            if (rate != null)
            {
                Add(actual, rate.Currency, log.Hours * rate.HourlyAmount);
                Add(forecast, rate.Currency, log.Hours * rate.HourlyAmount);
            }
        }

        foreach (var line in ledger.ManualCosts)
        {
            if (!Included(epicId, period: null, line.EpicTicketId, entryTicketId: null, line.CostDate))
            {
                continue;
            }

            Add(actual, line.Currency, line.Amount);
            Add(forecast, line.Currency, line.Amount);
        }

        foreach (var slice in ledger.RemainingEstimates)
        {
            if (slice.Hours <= 0 || !Included(epicId, period: null, slice.EpicTicketId, slice.TicketId, slice.AsOf))
            {
                continue;
            }

            var rate = ResolveRate(slice.UserId, slice.RoleIds, slice.AsOf, ledger.PersonRates, ledger.RoleRates);
            if (rate != null)
            {
                Add(forecast, rate.Currency, slice.Hours * rate.HourlyAmount);
            }
        }

        return forecast.Keys
            .Union(actual.Keys)
            .Select(currency => new HelpDeskCurrencyTotal
            {
                Currency = currency,
                Actual = actual.GetValueOrDefault(currency),
                Forecast = forecast.GetValueOrDefault(currency)
            })
            .ToList();
    }

    private static bool MatchesReport(ProjectBudget budget, Guid? epicId) =>
        epicId is not { } epic || epic == Guid.Empty || budget.EpicTicketId == epic;

    private static bool Included(ProjectBudget budget, Guid? entryEpicId, Guid? entryTicketId, DateTime at) =>
        budget.Covers(at) && HelpDeskBudgetRules.InBudgetScope(budget.EpicTicketId, entryEpicId, entryTicketId);

    private static bool Included(Guid? epicId, ProjectBudget? period, Guid? entryEpicId, Guid? entryTicketId, DateTime at)
    {
        if (epicId is { } epic && epic != Guid.Empty && !HelpDeskBudgetRules.InEpic(epic, entryEpicId, entryTicketId))
        {
            return false;
        }

        return period == null || period.Covers(at);
    }
}

public static class HelpDeskBudgetAdminSelection
{
    public static bool HasProjectAccess(
        Guid userId,
        IReadOnlyCollection<Guid> roleIds,
        IReadOnlyCollection<Guid> organizationUnitIds,
        IEnumerable<HelpDeskProjectAccessGrant> grants)
    {
        foreach (var grant in grants)
        {
            var matches = grant.PrincipalKind switch
            {
                HelpDeskProjectAccessPrincipalKind.User => grant.PrincipalId == userId,
                HelpDeskProjectAccessPrincipalKind.Role => roleIds.Contains(grant.PrincipalId),
                HelpDeskProjectAccessPrincipalKind.OrganizationUnit => organizationUnitIds.Contains(grant.PrincipalId),
                _ => false
            };
            if (matches)
            {
                return true;
            }
        }

        return false;
    }

    public static IReadOnlyList<Guid> Select(
        IReadOnlyCollection<Guid> viewAllUserIds,
        IReadOnlyCollection<Guid> manageUserIds,
        Func<Guid, bool> hasProjectAccess)
    {
        var selected = new HashSet<Guid>(viewAllUserIds);
        foreach (var userId in manageUserIds)
        {
            if (hasProjectAccess(userId))
            {
                selected.Add(userId);
            }
        }

        return selected.OrderBy(id => id).ToList();
    }
}
