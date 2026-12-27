using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sprints;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Projects;

public partial class ProjectHome
{
    [Parameter] public Guid ProjectId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject] protected IJSRuntime Js { get; set; } = default!;

    private IHelpDeskProjectAppService Projects => LazyGetRequiredService(ref _projects);
    private IHelpDeskProjectAppService? _projects;
    private ITicketSprintAppService Sprints => LazyGetRequiredService(ref _sprints);
    private ITicketSprintAppService? _sprints;

    private Guid _loadedProjectId;
    private int _toolbarEpoch;

    protected override void OnInitialized()
    {
        Chrome.Changed += OnChromeChanged;
    }

    private void OnChromeChanged()
    {
        if (Chrome.Back.HasDelegate)
        {
            return;
        }

        _toolbarEpoch++;
        _ = InvokeAsync(StateHasChanged);
    }

    public void Dispose() => Chrome.Changed -= OnChromeChanged;
    private string _tab = "work";
    private string _epicKey = string.Empty;
    private Guid? _epicId;
    private List<TicketEpicProgressDto> _epics = [];

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedProjectId == ProjectId)
        {
            return;
        }

        var query = QueryHelpers.ParseQuery(new Uri(NavigationManager.Uri).Query);
        if (query.TryGetValue("tab", out var tab) && !string.IsNullOrWhiteSpace(tab))
        {
            _tab = tab.ToString();
        }

        _loadedProjectId = ProjectId;
        var project = await Projects.GetAsync(ProjectId);
        PageLayout.Title = project.Name;
        try
        {
            _epics = await Sprints.GetEpicProgressAsync(ProjectId);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Epic progress could not be loaded for project {ProjectId}.", ProjectId);
            _epics = [];
        }
    }

    private async Task OnTabChanged(string? tab)
    {
        var next = string.IsNullOrWhiteSpace(tab) ? "work" : tab;
        if (string.Equals(_tab, next, StringComparison.Ordinal))
        {
            return;
        }

        _tab = next;
        var uri = NavigationManager.GetUriWithQueryParameter("tab", next);
        try
        {
            await Js.InvokeVoidAsync("history.replaceState", null, "", uri);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
        }
    }

    private void OnEpicChanged(string? value)
    {
        _epicKey = value ?? string.Empty;
        _epicId = Guid.TryParse(_epicKey, out var id) ? id : null;
    }
}
