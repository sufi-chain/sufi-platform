using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Blazor.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

public partial class VoiceProviderSettingsRedirect : SufiComComponentBase
{
    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    protected override void OnInitialized()
    {
        NavigationManager.NavigateTo(
            SettingsSectionLink.Redirect(NavigationManager.Uri, CommunicationsSettingsSection.Id, CommunicationsSettingsSection.VoiceTab),
            new NavigationOptions { ReplaceHistoryEntry = true });
    }
}
