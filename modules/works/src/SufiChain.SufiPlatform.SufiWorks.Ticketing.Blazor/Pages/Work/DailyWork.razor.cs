using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Work;

public partial class DailyWork
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private string _view = "queue";
    private bool _createOpen;
    private Guid? _projectId;
    private EventCallback _openCreate;

    protected override void OnInitialized()
    {
        _openCreate = EventCallback.Factory.Create(this, () => _createOpen = true);
        PageLayout.Title = L["Menu:DailyWork"];
        var query = QueryHelpers.ParseQuery(new Uri(NavigationManager.Uri).Query);
        if (query.TryGetValue("view", out var view) && !string.IsNullOrWhiteSpace(view))
        {
            _view = view.ToString();
        }

        if (query.TryGetValue("projectId", out var project) && Guid.TryParse(project, out var projectId))
        {
            _projectId = projectId;
        }

        if (query.TryGetValue("create", out var create) && create == "1")
        {
            _createOpen = true;
        }
    }

    private void SelectView(string view) => _view = view;

    private string WorkClass(string view) => _view == view ? "hd-work__tab--on" : string.Empty;

    private Task CloseCreateAsync()
    {
        _createOpen = false;
        return Task.CompletedTask;
    }
}
