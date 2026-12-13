using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;

public partial class ChatSettingsRedirect : ChatComponentBase
{
    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    protected override void OnInitialized()
    {
        NavigationManager.NavigateTo(
            SettingsSectionLink.Redirect(NavigationManager.Uri, ChatSettingsSection.Id),
            new NavigationOptions { ReplaceHistoryEntry = true });
    }
}
