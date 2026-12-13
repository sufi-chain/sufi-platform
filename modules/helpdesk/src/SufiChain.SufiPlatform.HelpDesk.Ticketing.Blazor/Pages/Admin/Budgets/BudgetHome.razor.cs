using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin.Budgets;

public partial class BudgetHome
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private IHelpDeskBudgetAppService Budgets => LazyGetRequiredService(ref _budgets);
    private IHelpDeskBudgetAppService? _budgets;

    private List<HelpDeskBudgetProjectOptionDto> _projects = [];
    private List<HelpDeskBudgetProjectChoiceDto> _choices = [];
    private bool _formOpen;
    private string _projectKey = string.Empty;
    private bool _includeMoney;
    private bool _includeHours;
    private decimal _moneyAmount;
    private decimal _hourAmount;
    private string _currency = "Irr";
    private DateOnly? _periodStartOn;
    private DateOnly? _periodEndOn;

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Ticketing:BudgetReport"];
        (PageLayout as IPageTrail).SetTail(new BreadcrumbItem(L["Ticketing:Budgets"]));
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _projects = await Budgets.GetProjectsAsync();
    }

    private async Task OpenAddAsync()
    {
        _choices = await Budgets.GetProjectChoicesAsync();
        _formOpen = true;
    }

    private Task OpenAsync(Guid projectId)
    {
        NavigationManager.NavigateTo($"/panel/helpdesk/budgets/{projectId}");
        return Task.CompletedTask;
    }

    private async Task AddBudgetAsync()
    {
        if (!Guid.TryParse(_projectKey, out var projectId))
        {
            await Message.WarnAsync(L["Ticketing:BudgetChooseProject"]);
            return;
        }

        if (!TryDate(_periodStartOn, endOfDay: false, out var start) || !TryDate(_periodEndOn, endOfDay: true, out var end))
        {
            await Message.WarnAsync(L["Ticketing:BudgetInvalidDate"]);
            return;
        }

        await Budgets.CreateBudgetAsync(new SaveHelpDeskProjectBudgetInput
        {
            ProjectId = projectId,
            MoneyAmount = _includeMoney ? _moneyAmount : null,
            Currency = _includeMoney ? ParseCurrency(_currency) : null,
            HourAmount = _includeHours ? _hourAmount : null,
            PeriodStart = start,
            PeriodEnd = end
        });
        _formOpen = false;
        await Message.SuccessAsync(L["Ticketing:BudgetSaved"]);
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

    private static decimal Remaining(HelpDeskBudgetProjectOptionDto project) =>
        Math.Max(0, project.PlannedMoney - project.ActualMoney);

    private static string Money(decimal value) => value.ToString("N0");

    private string Currency(string? currency) =>
        currency switch
        {
            "Usd" => L["Ticketing:BudgetUsd"],
            "Irr" => L["Ticketing:BudgetIrr"],
            _ => string.Empty
        };

    private static string Percent(decimal value, decimal planned) =>
        planned <= 0 ? "0%" : $"{(int)Math.Clamp(Math.Round(value / planned * 100m), 0, 100)}%";
}
