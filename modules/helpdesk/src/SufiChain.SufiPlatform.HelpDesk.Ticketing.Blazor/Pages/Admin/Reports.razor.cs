using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Reports;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class Reports : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketReportAppService TicketReportAppService => LazyGetRequiredService(ref _ticketReportAppService);
    private ITicketReportAppService? _ticketReportAppService;

    private TicketReportSummaryDto _summary = new();
    private CycleTimeReportDto _cycle = new();
    private List<CycleTimeItemDto> _slowest = [];
    private DateOnly? _fromOn;
    private DateOnly? _toOn;
    private long _open;
    private List<double> _statusValues = [];
    private List<string> _statusLabels = [];
    private List<double> _flowValues = [];
    private List<string> _flowLabels = [];

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(
            PageLayout,
            L["Menu:TicketingReports"],
            new BreadcrumbItem(L["Menu:Ticketing"], "/panel/helpdesk/work"),
            new BreadcrumbItem(L["Menu:TicketingReports"]));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        _fromOn = today.AddDays(-13);
        _toOn = today;
        await LoadAsync();
        await LoadFlowAsync();
    }

    private async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _summary = await TicketReportAppService.GetSummaryAsync(HelpDeskProjectId);
            var visible = _summary.ByStatus.Where(item => item.Count > 0).ToList();
            _open = visible.Where(item => !item.IsFinal).Sum(item => item.Count);
            _statusValues = visible.Select(item => (double)item.Count).ToList();
            _statusLabels = visible.Select(item => LocalizeStoredName(string.IsNullOrWhiteSpace(item.Name) ? item.Key : item.Name)).ToList();
        }, LoadingKeys.Load);
    }

    private async Task RefreshAsync()
    {
        await LoadAsync();
        await LoadFlowAsync();
    }

    private async Task LoadFlowAsync()
    {
        if (_fromOn is not DateOnly fromDay || _toOn is not DateOnly toDay)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var input = new GetFlowReportInput
            {
                ProjectId = HelpDeskProjectId,
                From = DateTime.SpecifyKind(fromDay.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc),
                To = DateTime.SpecifyKind(toDay.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)
            };
            var flow = await TicketReportAppService.GetCumulativeFlowAsync(input);
            var openIds = flow.Statuses.Where(status => !status.IsFinal).Select(status => status.StatusId).ToHashSet();
            _flowLabels = flow.Days.Select(day => day.Date.ToString("yyyy-MM-dd")).ToList();
            _flowValues = flow.Days
                .Select(day => (double)day.Counts.Where(count => openIds.Contains(count.StatusId)).Sum(count => count.Count))
                .ToList();
            _cycle = await TicketReportAppService.GetCycleTimeAsync(input);
            _slowest = _cycle.Items.OrderByDescending(item => item.Minutes).Take(10).ToList();
        }, LoadingKeys.Load);
    }

    private static string Hours(int? minutes) =>
        minutes is int value ? (value / 60d).ToString("0.##") : "—";

    private void OpenTicket(Guid id) => NavigationManager.NavigateTo($"/panel/helpdesk/tickets/{id}");
}
