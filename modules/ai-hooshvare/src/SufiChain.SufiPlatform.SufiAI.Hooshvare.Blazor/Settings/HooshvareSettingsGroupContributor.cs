using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Settings;

public class HooshvareSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<AIHooshvareResource>>();
        context.Groups.Add(new SettingComponentGroup
        {
            Id = "hooshvare",
            DisplayName = l["Settings:Hooshvare"],
            Description = l["Settings:Hooshvare:Hint"],
            Icon = "sparkles",
            ComponentType = typeof(HooshvareSettingsGroup),
            Policy = AIHooshvarePermissions.Settings,
            Order = 270
        });
        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(AIHooshvarePermissions.Settings);
    }
}
