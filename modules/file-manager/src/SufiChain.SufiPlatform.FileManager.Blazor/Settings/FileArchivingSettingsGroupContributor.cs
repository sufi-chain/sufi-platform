using SufiChain.SufiPlatform.Settings.Blazor.Settings;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Settings;

/// <summary>
/// Kept so an older host registration does not add a second side item.
/// Archive settings are a group inside the file-manager section.
/// </summary>
public class FileArchivingSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        return Task.CompletedTask;
    }

    public Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        return Task.FromResult(false);
    }
}
