using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Admin;

/// <summary>
/// Keeps the old inboxes URL from returning 404. The list call runs before navigation,
/// while this component's scope is still alive.
/// </summary>
public partial class LegacyLiveChatInboxesPage
{
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    /// <summary>
    /// A trailing slash is a separate template. Declaring the slash itself is the same
    /// route and makes the Blazor route table ambiguous.
    /// </summary>
    [Parameter] public string? Unused { get; set; }

    private IHelpDeskProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IHelpDeskProjectAppService? _projectAppService;

    protected override async Task OnInitializedAsync()
    {
        if (!string.IsNullOrEmpty(Unused))
        {
            NavigationManager.NavigateTo("/404", new NavigationOptions { ReplaceHistoryEntry = true });
            return;
        }

        var result = await ProjectAppService.GetListAsync(new GetHelpDeskProjectsInput
        {
            SkipCount = 0,
            MaxResultCount = 1
        });

        Guid? onlyProjectId = result.TotalCount == 1 && result.Items.Count == 1
            ? result.Items[0].Id
            : null;
        var target = LegacyLiveChatInboxesRoute.Resolve(result.TotalCount, onlyProjectId);
        NavigationManager.NavigateTo(target, new NavigationOptions { ReplaceHistoryEntry = true });
    }
}
