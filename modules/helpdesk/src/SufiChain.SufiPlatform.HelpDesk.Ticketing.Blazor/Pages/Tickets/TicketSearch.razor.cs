using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;

public partial class TicketSearch
{
    private static class LoadingKeys
    {
        public const string Search = "jql-search";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketJqlSearchAppService SearchService => LazyGetRequiredService(ref _searchService);
    private ITicketJqlSearchAppService? _searchService;

    private SbDataGrid<TicketListDto>? _gridRef;
    private string? _query;
    private int _pageIndex;
    private int _pageSize = 20;
    private long _totalCount;
    private bool _searched;
    private List<TicketJqlSuggestionDto> _suggestions = [];
    private List<TicketJqlDiagnosticDto> _errors = [];

    protected override void OnInitialized()
    {
        PageLayout.Title = L["Menu:TicketingSearch"];
        (PageLayout as IPageTrail).SetTail(
            new BreadcrumbItem(L["Menu:Ticketing"], "/panel/helpdesk/work"),
            new BreadcrumbItem(L["Menu:TicketingSearch"]));
    }

    private async Task SuggestAsync()
    {
        var text = _query ?? string.Empty;
        _suggestions = await SearchService.SuggestAsync(new TicketJqlSuggestInput
        {
            Text = text,
            Caret = text.Length
        });
    }

    private async Task ApplySuggestion(TicketJqlSuggestionDto suggestion)
    {
        var text = _query ?? string.Empty;
        var from = Math.Clamp(suggestion.ReplaceFrom, 0, text.Length);
        var to = Math.Clamp(suggestion.ReplaceTo, from, text.Length);
        _query = string.Concat(text.AsSpan(0, from), suggestion.Insert, text.AsSpan(to));
        await SuggestAsync();
    }

    private async Task SearchAsync()
    {
        _searched = true;
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? LoadPageAsync(),
            LoadingKeys.Search);
    }

    private async Task<SbDataResponse<TicketListDto>> LoadAsync(SbDataRequest request)
    {
        if (!_searched)
        {
            return new SbDataResponse<TicketListDto>([], 0);
        }

        _pageIndex = request.PageIndex;
        _pageSize = request.PageSize;
        return await LoadPageAsync();
    }

    private async Task<SbDataResponse<TicketListDto>> LoadPageAsync()
    {
        var result = await SearchService.SearchAsync(new TicketJqlSearchInput
        {
            Query = _query,
            SkipCount = Math.Max(0, _pageIndex * _pageSize),
            MaxResultCount = _pageSize
        });
        _errors = result.Errors ?? [];
        _totalCount = result.IsValid ? result.TotalCount : 0;
        var items = result.IsValid ? result.Items ?? [] : [];
        return new SbDataResponse<TicketListDto>(items, _totalCount);
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await ExecuteWithLoadingAsync(() => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask, LoadingKeys.Search);
    }

    private async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(() => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask, LoadingKeys.Search);
    }

    private void OpenAsync(Guid id) =>
        NavigationManager.NavigateTo($"/panel/helpdesk/tickets/{id}");
}
