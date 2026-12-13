using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiForms.Localization;
using SufiChain.SufiPlatform.SufiForms.Permissions;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Settings;

public class FormsSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<SufiFormsResource>>();
        context.Groups.Add(new SettingComponentGroup
        {
            Id = "forms",
            DisplayName = l["Settings:Forms"],
            Description = l["Settings:Forms:Hint"],
            Icon = "clipboard-list",
            ComponentType = typeof(FormsSettingsGroup),
            Policy = SufiFormsPermissions.Settings.Manage,
            Order = 280
        });
        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(SufiFormsPermissions.Settings.Manage);
    }
}
