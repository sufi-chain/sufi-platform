using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.Users;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin.Budgets;

public partial class BudgetReport
{
    [Parameter] public Guid ProjectId { get; set; }

    [Parameter] public Guid? EpicId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private IHelpDeskBudgetAppService Budgets => LazyGetRequiredService(ref _budgets);
    private IHelpDeskBudgetAppService? _budgets;

    private HelpDeskBudgetReportDto? _report;
    private bool _blockWorkLogs;
    private bool _budgetFormOpen;
    private bool _manualFormOpen;
    private bool _roleFormOpen;
    private bool _personFormOpen;
    private bool _includeMoney;
    private bool _includeHours;
    private decimal _moneyAmount;
    private decimal _hourAmount;
    private string _currency = "Irr";
    private DateOnly? _periodStartOn;
    private DateOnly? _periodEndOn;
    private DateOnly? _manualOn;
    private decimal _manualAmount;
    private string _manualCurrency = "Irr";
    private string _manualDescription = string.Empty;
    private Guid? _roleId;
    private decimal _roleAmount;
    private string _roleCurrency = "Irr";
    private DateOnly? _roleFromOn;
    private DateOnly? _roleToOn;
    private Guid? _personId;
    private decimal _personAmount;
    private string _personCurrency = "Irr";
    private DateOnly? _personFromOn;
    private DateOnly? _personToOn;
    private readonly Dictionary<Guid, string> _subjectNames = new();
    private string? _exportHref;
    private string? _exportName;
    private string _section = "budget";

    protected override async Task OnParametersSetAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _report = await Budgets.GetReportAsync(new GetHelpDeskBudgetReportInput
        {
            ProjectId = ProjectId,
            EpicTicketId = EpicId
        });
        _blockWorkLogs = _report.BlockWorkLogsWhenOverBudget;
        await RememberSubjectsAsync(_report);
        PublishToolbar();
        var crumbs = new List<BreadcrumbItem>
        {
            new(L["Ticketing:Budgets"], "/panel/helpdesk/budgets"),
            new(_report.ProjectName)
        };
        if (EpicId.HasValue)
        {
            crumbs.Add(new BreadcrumbItem(L["Ticketing:BudgetScopeEpic"]));
        }

        UseStandaloneChrome(PageLayout, L["Ticketing:BudgetReport"], crumbs.ToArray());
    }

    private async Task ExportAsync()
    {
        var export = await Budgets.ExportAsync(new GetHelpDeskBudgetReportInput
        {
            ProjectId = ProjectId,
            EpicTicketId = EpicId
        });
        _exportName = export.FileName;
        _exportHref = "data:text/csv;charset=utf-8," + Uri.EscapeDataString("\uFEFF" + export.Content);
        PublishToolbar();
    }

    private void OnSectionChanged(string? section)
    {
        _section = string.IsNullOrWhiteSpace(section) ? "budget" : section;
        PublishToolbar();
    }

    private Task OpenBudgetFormAsync()
    {
        _budgetFormOpen = true;
        return InvokeAsync(StateHasChanged);
    }

    private Task OpenManualFormAsync()
    {
        _manualFormOpen = true;
        return InvokeAsync(StateHasChanged);
    }

    private Task OpenRoleFormAsync()
    {
        _roleFormOpen = true;
        return InvokeAsync(StateHasChanged);
    }

    private Task OpenPersonFormAsync()
    {
        _personFormOpen = true;
        return InvokeAsync(StateHasChanged);
    }

    private void PublishToolbar()
    {
        ToolbarActions.Publish(
            ExportAsync,
            _exportHref,
            _exportName,
            _section == "budget" ? OpenBudgetFormAsync : null,
            _section == "manual" ? OpenManualFormAsync : null,
            _section == "rates" ? OpenRoleFormAsync : null,
            _section == "rates" ? OpenPersonFormAsync : null,
            _section == "budget" ? SaveBlockAsync : null);
    }

    public void Dispose() => ToolbarActions.Clear();

    private async Task SaveBlockAsync()
    {
        await Budgets.SaveBlockSettingAsync(new SaveHelpDeskBudgetBlockSettingInput
        {
            ProjectId = ProjectId,
            BlockWorkLogsWhenOverBudget = _blockWorkLogs
        });
        await Message.SuccessAsync(L["Ticketing:BudgetSaved"]);
        await LoadAsync();
    }

    private async Task AddBudgetAsync()
    {
        if (!TryDate(_periodStartOn, endOfDay: false, out var start) || !TryDate(_periodEndOn, endOfDay: true, out var end))
        {
            await Message.WarnAsync(L["Ticketing:BudgetInvalidDate"]);
            return;
        }

        await Budgets.CreateBudgetAsync(new SaveHelpDeskProjectBudgetInput
        {
            ProjectId = ProjectId,
            EpicTicketId = EpicId,
            MoneyAmount = _includeMoney ? _moneyAmount : null,
            Currency = _includeMoney ? ParseCurrency(_currency) : null,
            HourAmount = _includeHours ? _hourAmount : null,
            PeriodStart = start,
            PeriodEnd = end
        });
        _budgetFormOpen = false;
        await Message.SuccessAsync(L["Ticketing:BudgetSaved"]);
        await LoadAsync();
    }

    private async Task DeleteBudgetAsync(Guid id)
    {
        await Budgets.DeleteBudgetAsync(id);
        await LoadAsync();
    }

    private async Task AddManualAsync()
    {
        if (!TryDate(_manualOn, endOfDay: false, out var date) || date == null)
        {
            await Message.WarnAsync(L["Ticketing:BudgetInvalidDate"]);
            return;
        }

        await Budgets.CreateManualCostAsync(new SaveHelpDeskManualCostInput
        {
            ProjectId = ProjectId,
            EpicTicketId = EpicId,
            CostDate = date.Value,
            Amount = _manualAmount,
            Currency = ParseCurrency(_manualCurrency),
            Description = _manualDescription
        });
        _manualFormOpen = false;
        await Message.SuccessAsync(L["Ticketing:BudgetSaved"]);
        await LoadAsync();
    }

    private async Task DeleteManualAsync(Guid id)
    {
        await Budgets.DeleteManualCostAsync(id);
        await LoadAsync();
    }

    private async Task AddRoleRateAsync()
    {
        if (_roleId is not Guid roleId)
        {
            await Message.WarnAsync(L["Ticketing:BudgetInvalidGuid"]);
            return;
        }

        if (!TryDate(_roleFromOn, endOfDay: false, out var from) || !TryDate(_roleToOn, endOfDay: true, out var to))
        {
            await Message.WarnAsync(L["Ticketing:BudgetInvalidDate"]);
            return;
        }

        await Budgets.CreateRoleRateAsync(new SaveHelpDeskHourlyRateInput
        {
            ProjectId = ProjectId,
            SubjectId = roleId,
            HourlyAmount = _roleAmount,
            Currency = ParseCurrency(_roleCurrency),
            EffectiveFrom = from,
            EffectiveTo = to
        });
        _roleFormOpen = false;
        await Message.SuccessAsync(L["Ticketing:BudgetSaved"]);
        await LoadAsync();
    }

    private async Task AddPersonRateAsync()
    {
        if (_personId is not Guid personId)
        {
            await Message.WarnAsync(L["Ticketing:BudgetInvalidGuid"]);
            return;
        }

        if (!TryDate(_personFromOn, endOfDay: false, out var from) || !TryDate(_personToOn, endOfDay: true, out var to))
        {
            await Message.WarnAsync(L["Ticketing:BudgetInvalidDate"]);
            return;
        }

        await Budgets.CreatePersonRateAsync(new SaveHelpDeskHourlyRateInput
        {
            ProjectId = ProjectId,
            SubjectId = personId,
            HourlyAmount = _personAmount,
            Currency = ParseCurrency(_personCurrency),
            EffectiveFrom = from,
            EffectiveTo = to
        });
        _personFormOpen = false;
        await Message.SuccessAsync(L["Ticketing:BudgetSaved"]);
        await LoadAsync();
    }

    private async Task DeleteRoleRateAsync(Guid id)
    {
        await Budgets.DeleteRoleRateAsync(id);
        await LoadAsync();
    }

    private async Task DeletePersonRateAsync(Guid id)
    {
        await Budgets.DeletePersonRateAsync(id);
        await LoadAsync();
    }

    private static HelpDeskBudgetCurrency ParseCurrency(string value) =>
        Enum.Parse<HelpDeskBudgetCurrency>(value, ignoreCase: true);

    private static bool TryDate(DateOnly? day, bool endOfDay, out DateTime? value)
    {
        if (day is not DateOnly date)
        {
            value = null;
            return true;
        }

        var utc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        value = endOfDay ? utc.Date.AddDays(1).AddTicks(-1) : utc.Date;
        return true;
    }

    private string SubjectName(Guid id) =>
        _subjectNames.TryGetValue(id, out var name) ? name : L["Ticketing:BudgetSubject"];

    private Task OnRoleChanged(Guid? id)
    {
        _roleId = id;
        return Task.CompletedTask;
    }

    private Task OnPersonChanged(Guid? id)
    {
        _personId = id;
        return Task.CompletedTask;
    }

    private async Task RememberSubjectsAsync(HelpDeskBudgetReportDto report)
    {
        var roles = LazyGetRequiredService(ref _roles);
        var users = LazyGetRequiredService(ref _users);
        foreach (var rate in report.RoleRates)
        {
            if (_subjectNames.ContainsKey(rate.SubjectId))
            {
                continue;
            }

            var role = await TryGetRoleAsync(roles, rate.SubjectId);
            if (!string.IsNullOrWhiteSpace(role?.Name))
            {
                _subjectNames[rate.SubjectId] = role.Name;
            }
        }

        foreach (var rate in report.PersonRates)
        {
            if (_subjectNames.ContainsKey(rate.SubjectId))
            {
                continue;
            }

            try
            {
                var user = await users.GetAsync(rate.SubjectId);
                _subjectNames[rate.SubjectId] = user.DisplayName;
            }
            catch (Exception)
            {
            }
        }
    }

    private static async Task<IdentityRoleDto?> TryGetRoleAsync(IIdentityRoleAppService roles, Guid id)
    {
        try
        {
            return await roles.GetAsync(id);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private IIdentityRoleAppService? _roles;
    private IUserLookupAppService? _users;

    private decimal PlannedTotal() => _report?.Rows.Sum(row => row.PlannedMoney ?? 0) ?? 0;

    private decimal ActualTotal() => _report?.Rows.Sum(row => row.ActualMoney) ?? 0;

    private decimal ForecastTotal() => _report?.Rows.Sum(row => row.ForecastMoney) ?? 0;

    private decimal RemainingTotal() => Math.Max(0, PlannedTotal() - ActualTotal());

    private static int BudgetPercent(decimal value, decimal planned) =>
        planned <= 0 ? 0 : (int)Math.Clamp(Math.Round(value / planned * 100m), 0, 100);

    private static string Money(decimal? value) => value?.ToString("N0", CultureInfo.CurrentCulture) ?? "-";

    private string CurrencyLabel()
    {
        var currencies = _report?.Rows
            .Select(row => row.Currency)
            .Where(currency => currency.HasValue)
            .Select(currency => currency!.Value)
            .Distinct()
            .ToList() ?? [];
        if (currencies.Count != 1)
        {
            return string.Empty;
        }

        return currencies[0] == HelpDeskBudgetCurrency.Usd
            ? L["Ticketing:BudgetUsd"]
            : L["Ticketing:BudgetIrr"];
    }

    private string Scope(HelpDeskBudgetEvaluationDto row) =>
        row.EpicTicketId.HasValue ? L["Ticketing:BudgetScopeEpic"] : L["Ticketing:BudgetScopeProject"];

    private string RowCurrency(HelpDeskBudgetEvaluationDto row) =>
        row.Currency switch
        {
            HelpDeskBudgetCurrency.Usd => L["Ticketing:BudgetUsd"],
            HelpDeskBudgetCurrency.Irr => L["Ticketing:BudgetIrr"],
            _ => "-"
        };

    private string Period(HelpDeskBudgetEvaluationDto row)
    {
        var budget = _report?.Budgets.FirstOrDefault(item => item.Id == row.BudgetId);
        if (budget?.PeriodStart == null && budget?.PeriodEnd == null)
        {
            return L["Ticketing:Unscheduled"];
        }

        var start = budget?.PeriodStart?.ToString("d", CultureInfo.CurrentCulture) ?? "—";
        var end = budget?.PeriodEnd?.ToString("d", CultureInfo.CurrentCulture) ?? "—";
        return $"{start} – {end}";
    }

    private static decimal RowRemaining(HelpDeskBudgetEvaluationDto row) =>
        Math.Max(0, (row.PlannedMoney ?? 0) - row.ActualMoney);

    private static int Percent(decimal value, decimal planned) => BudgetPercent(value, planned);
}
