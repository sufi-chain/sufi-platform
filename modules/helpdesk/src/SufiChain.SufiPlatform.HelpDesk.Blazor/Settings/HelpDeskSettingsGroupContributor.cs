using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.HelpDesk.Localization;
using SufiChain.SufiPlatform.HelpDesk.Permissions;

namespace SufiChain.SufiPlatform.HelpDesk.Settings;

public class HelpDeskSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<HelpDeskResource>>();
        context.Groups.Add(new SettingComponentGroup
        {
            Id = "helpdesk",
            DisplayName = l["Settings:HelpDesk"],
            Description = l["Settings:HelpDesk:Hint"],
            Icon = "life-buoy",
            ComponentType = typeof(HelpDeskSettingsGroup),
            Policy = HelpDeskPermissions.Settings.Manage,
            Order = 230
        });
        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(HelpDeskPermissions.Settings.Manage);
    }
}
