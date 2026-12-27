using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Components;

public partial class LiveChatInboxesTab
{
    private static class LoadingKeys
    {
        public const string Load = "load-inboxes";
        public const string Save = "save-inbox";
    }

    [Parameter] public Guid ProjectId { get; set; }

    [CascadingParameter] public ProjectSettingsSectionActions? SectionActions { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ILiveChatInboxAppService InboxAppService => LazyGetRequiredService(ref _inboxAppService);
    private ILiveChatInboxAppService? _inboxAppService;

    private IReadOnlyList<LiveChatInboxConfigDto> Inboxes { get; set; } = Array.Empty<LiveChatInboxConfigDto>();

    private Guid _loadedProjectId;
    private bool _loaded;
    private bool _loadFailed;

    protected override void OnInitialized()
    {
        SectionActions?.RegisterAdd(ProjectSettingsSections.LiveChatInboxes, L["LiveChat:AddInbox"], OpenCreate);
        base.OnInitialized();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SectionActions?.Clear(ProjectSettingsSections.LiveChatInboxes);
        }

        base.Dispose(disposing);
    }

    protected override async Task OnParametersSetAsync()
    {
        if (ProjectId != Guid.Empty && ProjectId != _loadedProjectId)
        {
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var failed = false;
        try
        {
            var result = await InboxAppService.GetListByProjectAsync(ProjectId, includeInactive: true);
            Inboxes = result.Items;
        }
        catch (Exception exception)
        {
            failed = true;
            Logger.LogWarning(exception, "Live chat inboxes could not be loaded for {ProjectId}.", ProjectId);
        }
        finally
        {
            _loaded = true;
            _loadFailed = failed;
            _loadedProjectId = ProjectId;
        }
    }

    private void OpenCreate()
    {
        NavigationManager.NavigateTo(LiveChatInboxEditorPage.CreateRoute(ProjectId));
    }

    private void OpenEdit(LiveChatInboxConfigDto inbox)
    {
        NavigationManager.NavigateTo(LiveChatInboxEditorPage.EditRoute(ProjectId, inbox.Id));
    }

    private async Task DeleteAsync(LiveChatInboxConfigDto inbox)
    {
        if (!await Message.ConfirmAsync(L["AreYouSure"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await InboxAppService.DeleteAsync(inbox.Id);
            await Message.SuccessAsync(L["DeletedSuccessfully"]);
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private async Task RotateTokenAsync(Guid id)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await InboxAppService.RotateEmbedTokenAsync(id);
            await Message.SuccessAsync(L["LiveChat:RotateEmbedToken"]);
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private Task OpenVisitorPageAsync(LiveChatInboxConfigDto inbox)
    {
        var url = LiveChatEmbedSnippet.BuildPublicPageUrl(NavigationManager.BaseUri.TrimEnd('/'), inbox.EmbedToken);
        NavigationManager.NavigateTo(url, forceLoad: true);
        return Task.CompletedTask;
    }
}
