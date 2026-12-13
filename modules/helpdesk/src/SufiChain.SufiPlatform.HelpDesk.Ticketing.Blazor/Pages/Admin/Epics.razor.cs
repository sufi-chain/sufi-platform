using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Menus;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class Epics : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public Guid? ProjectId { get; set; }

    private ITicketSprintAppService Sprints => LazyGetRequiredService(ref _sprints);
    private ITicketSprintAppService? _sprints;
    private ITicketAppService Tickets => LazyGetRequiredService(ref _tickets);
    private ITicketAppService? _tickets;

    private List<TicketProjectFilterOptionDto> _projects = [];
    private List<TicketEpicProgressDto> _items = [];
    private string _projectKey = string.Empty;
    private Guid? _projectId;
    private IReadOnlyList<double> _percents = [];
    private IReadOnlyList<string> _labels = [];

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(
            PageLayout,
            L["Menu:TicketingEpics"],
            new BreadcrumbItem(L["Menu:TicketingBacklog"], TicketingMenus.BacklogUrl),
            new BreadcrumbItem(L["Menu:TicketingEpics"]));
        var options = await Tickets.GetProjectFilterOptionsAsync();
        _projects = options.Projects;
        var initial = ProjectId ?? HelpDeskProjectId ?? (_projects.Count == 1 ? _projects[0].Id : (Guid?)null);
        if (initial.HasValue)
        {
            await OnProjectChangedAsync(initial.Value.ToString());
        }
    }

    private async Task OnProjectChangedAsync(string? value)
    {
        _projectKey = value ?? string.Empty;
        _projectId = Guid.TryParse(_projectKey, out var id) ? id : null;
        await LoadAsync();
    }

    private async Task RefreshAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        if (!_projectId.HasValue)
        {
            _items = [];
            _percents = [];
            _labels = [];
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _items = await Sprints.GetEpicProgressAsync(_projectId.Value);
            _percents = _items.Select(item => (double)item.ProgressPercent).ToList();
            _labels = _items.Select(item => item.Subject).ToList();
        }, LoadingKeys.Load);
    }
}
