using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Versions;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class Roadmap
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "projectId")]
    public string? ProjectIdQuery { get; set; }

    private ITicketReleaseAppService Releases => LazyGetRequiredService(ref _releases);
    private ITicketReleaseAppService? _releases;
    private ITicketAppService Tickets => LazyGetRequiredService(ref _tickets);
    private ITicketAppService? _tickets;

    private List<TicketProjectFilterOptionDto> _projects = [];
    private TicketRoadmapDto _roadmap = new();
    private string _projectId = string.Empty;

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(
            PageLayout,
            L["Menu:TicketingRoadmap"],
            new BreadcrumbItem(L["Menu:Ticketing"], "/panel/helpdesk/work"),
            new BreadcrumbItem(L["Menu:TicketingRoadmap"]));
        _projects = (await Tickets.GetProjectFilterOptionsAsync()).Projects;
        _projectId = HelpDeskProjectId?.ToString()
            ?? (Guid.TryParse(ProjectIdQuery, out _) ? ProjectIdQuery! : null)
            ?? _projects.FirstOrDefault()?.Id.ToString()
            ?? string.Empty;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!Guid.TryParse(_projectId, out var projectId))
        {
            _roadmap = new TicketRoadmapDto();
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _roadmap = await Releases.GetRoadmapAsync(projectId);
        }, "roadmap");
    }
}
