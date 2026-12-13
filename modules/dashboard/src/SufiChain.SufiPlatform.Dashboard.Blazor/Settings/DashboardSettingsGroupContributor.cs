using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.Dashboard.Localization;
using SufiChain.SufiPlatform.Dashboard.Permissions;

namespace SufiChain.SufiPlatform.Dashboard.Blazor.Settings;

public class DashboardSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<SufiDashboardResource>>();
        context.Groups.Add(new SettingComponentGroup
        {
            Id = "dashboard",
            DisplayName = l["Settings:Dashboard"],
            Description = l["Settings:Dashboard:Hint"],
            Icon = "layout-dashboard",
            ComponentType = typeof(DashboardSettingsGroup),
            Policy = DashboardPermissions.Settings.Manage,
            Order = 300
        });
        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(DashboardPermissions.Settings.Manage);
    }
}
