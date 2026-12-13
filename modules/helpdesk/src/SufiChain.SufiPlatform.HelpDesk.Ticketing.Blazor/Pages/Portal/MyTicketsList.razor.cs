using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Portal;

public partial class MyTicketsList : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadTickets = "load-tickets";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketPortalAppService TicketPortalAppService => LazyGetRequiredService(ref _ticketPortalAppService);
    private ITicketPortalAppService? _ticketPortalAppService;
    private ITicketWorkflowAppService WorkflowAppService => LazyGetRequiredService(ref _workflowAppService);
    private ITicketWorkflowAppService? _workflowAppService;
    private List<TicketWorkflowStatusOptionDto> _statusOptions = [];

    private SbDataGrid<TicketListDto>? _gridRef;
    private int _pageIndex;
    private int _pageSize = 20;
    private long _totalCount;
    private string? _keyword;
    private string _status = string.Empty;

    private bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(_keyword) ||
        !string.IsNullOrWhiteSpace(_status);

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Menu:MyTickets"];
        _statusOptions = (await WorkflowAppService.GetStatusOptionsAsync()).Where(status => status.ShowOnPortal).ToList();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await ExecuteWithLoadingAsync(
                () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
                LoadingKeys.LoadTickets);
        }
    }

    private async Task<SbDataResponse<TicketListDto>> LoadTicketsDataAsync(SbDataRequest request)
    {
        var result = await TicketPortalAppService.GetMyListAsync(new GetMyTicketsInput
        {
            Sorting = request.Sorts.Count > 0
                ? string.Join(", ", request.Sorts.Select(s => s.Direction == SbSortDirection.Descending ? $"{s.Field} DESC" : s.Field))
                : "CreationTime",
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            MaxResultCount = request.PageSize,
            Keyword = request.GetFilterValue("Subject", "Number") ?? _keyword,
            WorkflowStatusIds = Guid.TryParse(request.GetFilterValue("Status") ?? _status, out var statusId) ? [statusId] : null
        });

        _totalCount = result.TotalCount;
        return new SbDataResponse<TicketListDto>(result.Items, result.TotalCount);
    }

    private string PortalStatusText(TicketListDto ticket)
    {
        var stored = string.IsNullOrWhiteSpace(ticket.PortalLabel) ? ticket.WorkflowStatusName : ticket.PortalLabel;
        return LocalizeStoredName(stored);
    }

    private Task CreateTicketAsync()
    {
        NavigationManager.NavigateTo("/panel/portal/helpdesk/my-tickets/new");
        return Task.CompletedTask;
    }

    private Task OpenTicketAsync(Guid id)
    {
        NavigationManager.NavigateTo($"/panel/portal/helpdesk/my-tickets/{id}");
        return Task.CompletedTask;
    }

    private async Task RefreshAsync()
    {
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTickets);
    }

    private async Task ApplyFiltersAsync()
    {
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTickets);
    }

    private async Task ClearFiltersAsync()
    {
        _keyword = null;
        _status = string.Empty;
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTickets);
    }

    private async Task HandleFilterKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await ApplyFiltersAsync();
        }
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTickets);
    }

    private async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTickets);
    }

    private SbColor GetPriorityColor(TicketPriority priority) => priority switch
    {
        TicketPriority.Low => SbColor.Muted,
        TicketPriority.Normal => SbColor.Info,
        TicketPriority.High => SbColor.Warning,
        TicketPriority.Urgent => SbColor.Danger,
        TicketPriority.Critical => SbColor.Danger,
        _ => SbColor.Default
    };

    private string GetPriorityText(TicketPriority priority) => L[$"TicketPriority:{priority}"];
}
