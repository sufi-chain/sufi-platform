using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Permissions;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Settings;

public class CmsSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<SufiCMSResource>>();
        context.Groups.Add(new SettingComponentGroup
        {
            Id = "cms",
            DisplayName = l["Settings:Cms"],
            Description = l["Settings:Cms:Hint"],
            Icon = "layers",
            ComponentType = typeof(CmsSettingsGroup),
            Policy = CMSPermissions.Settings.Manage,
            Order = 240
        });
        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(CMSPermissions.Settings.Manage);
    }
}
