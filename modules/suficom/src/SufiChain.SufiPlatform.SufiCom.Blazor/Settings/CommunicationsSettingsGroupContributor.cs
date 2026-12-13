using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Settings;

/// <summary>
/// One Communications section. Provider tabs need configuration permission and a channel feature.
/// Retention is included for the settings permission, including when no channel feature is on.
/// </summary>
public class CommunicationsSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<SufiComResource>>();

        context.Groups.Add(new SettingComponentGroup
        {
            Id = CommunicationsSettingsSection.Id,
            DisplayName = l["SettingsSection:Communications"],
            Description = l["SettingsSection:Communications:Description"],
            Icon = "message-square",
            ComponentType = typeof(CommunicationsSettingsGroup),
            Policy = SufiComPermissions.Admin.Configuration.Manage,
            Order = CommunicationsSettingsSection.Order
        });

        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        if (await authorizationService.IsGrantedAsync(SufiComPermissions.Admin.Settings.Manage))
        {
            return true;
        }

        if (!await authorizationService.IsGrantedAsync(SufiComPermissions.Admin.Configuration.Manage))
        {
            return false;
        }

        var features = context.GetRequiredService<IFeatureChecker>();
        return await features.IsEnabledAsync(SufiComFeatures.Names.EmailChannel)
            || await features.IsEnabledAsync(SufiComFeatures.Names.Sms)
            || await features.IsEnabledAsync(SufiComFeatures.Names.VoiceChannel);
    }
}
