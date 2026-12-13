using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Versions;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class Versions
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private ITicketReleaseAppService Releases => LazyGetRequiredService(ref _releases);
    private ITicketReleaseAppService? _releases;
    private ITicketAppService Tickets => LazyGetRequiredService(ref _tickets);
    private ITicketAppService? _tickets;

    private List<TicketProjectFilterOptionDto> _projects = [];
    private List<TicketVersionDto> _versions = [];
    private List<TicketComponentDto> _components = [];
    private string _projectId = string.Empty;
    private string _versionName = string.Empty;
    private string _releaseDate = string.Empty;
    private string _componentName = string.Empty;

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(
            PageLayout,
            L["Menu:TicketingVersions"],
            new BreadcrumbItem(L["Menu:Ticketing"], "/panel/helpdesk/work"),
            new BreadcrumbItem(L["Menu:TicketingVersions"]));
        _projects = (await Tickets.GetProjectFilterOptionsAsync()).Projects;
        _projectId = HelpDeskProjectId?.ToString() ?? _projects.FirstOrDefault()?.Id.ToString() ?? string.Empty;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!Guid.TryParse(_projectId, out var projectId))
        {
            _versions = [];
            _components = [];
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _versions = await Releases.GetVersionsAsync(projectId);
            _components = await Releases.GetComponentsAsync(projectId);
        }, "versions");
    }

    private async Task CreateVersionAsync()
    {
        if (!Guid.TryParse(_projectId, out var projectId) || string.IsNullOrWhiteSpace(_versionName))
        {
            return;
        }

        DateTime? releaseDate = DateTime.TryParse(_releaseDate, out var parsed)
            ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
            : null;
        await Releases.CreateVersionAsync(new SaveTicketVersionInput
        {
            ProjectId = projectId,
            Name = _versionName,
            ReleaseDate = releaseDate
        });
        _versionName = string.Empty;
        _releaseDate = string.Empty;
        await LoadAsync();
    }

    private async Task CreateComponentAsync()
    {
        if (!Guid.TryParse(_projectId, out var projectId) || string.IsNullOrWhiteSpace(_componentName))
        {
            return;
        }

        await Releases.CreateComponentAsync(new SaveTicketComponentInput
        {
            ProjectId = projectId,
            Name = _componentName,
            IsActive = true
        });
        _componentName = string.Empty;
        await LoadAsync();
    }

    private async Task ReleaseAsync(Guid id)
    {
        await Releases.ReleaseVersionAsync(id);
        await LoadAsync();
    }

    private async Task ArchiveAsync(Guid id)
    {
        await Releases.ArchiveVersionAsync(id);
        await LoadAsync();
    }
}
