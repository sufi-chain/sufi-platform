using SufiChain.SufiPlatform.Settings.Blazor.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Settings;

/// <summary>
/// Retention now lives on the Communications section. This contributor stays registered nowhere
/// and adds no group, so an old composition cannot bring <c>section=suficom</c> back.
/// </summary>
public class SufiComSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context) => Task.CompletedTask;

    public Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context) => Task.FromResult(false);
}
