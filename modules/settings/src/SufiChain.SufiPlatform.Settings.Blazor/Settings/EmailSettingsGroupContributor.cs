using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Localization;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.Settings.Blazor.Settings;

/// <summary>
/// Contributes Email settings group to the settings page.
/// </summary>
public class EmailSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<SufiSettingsResource>>();
        var currentTenant = context.GetRequiredService<ICurrentTenant>();

        context.Groups.Add(new SettingComponentGroup
        {
            Id = "email",
            DisplayName = l[EmailSettingsHostLock.GroupDisplayKey(currentTenant.IsAvailable)],
            Icon = "mail",
            ComponentType = typeof(EmailSettingsGroup),
            Policy = SettingsPermissions.Emailing,
            Order = 100
        });

        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(SettingsPermissions.Emailing);
    }
}
