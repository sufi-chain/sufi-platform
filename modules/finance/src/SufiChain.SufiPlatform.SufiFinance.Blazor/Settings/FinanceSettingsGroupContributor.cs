using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Settings;

public class FinanceSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<SufiFinanceResource>>();
        context.Groups.Add(new SettingComponentGroup
        {
            Id = "finance",
            DisplayName = l["Settings:Finance"],
            Description = l["Settings:Finance:Hint"],
            Icon = "wallet",
            ComponentType = typeof(FinanceSettingsGroup),
            Policy = SufiFinancePermissions.Settings.Manage,
            Order = 215
        });
        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(SufiFinancePermissions.Settings.Manage);
    }
}
