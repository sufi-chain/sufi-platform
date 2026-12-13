using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.Branding.Localization;
using SufiChain.SufiPlatform.Branding.Permissions;

namespace SufiChain.SufiPlatform.Branding.Blazor.Settings;

/// <summary>
/// Contributes the "Tenant Branding" settings group to the Setting Management UI.
/// Visible to host and tenant admins granted branding permission.
/// </summary>
public class TenantBrandingSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<SufiBrandingResource>>();

        context.Groups.Add(new SettingComponentGroup
        {
            Id = "tenant-branding",
            DisplayName = l["TenantBranding"],
            Icon = "palette",
            ComponentType = typeof(TenantBrandingSettingsGroup),
            Policy = BrandingPermissions.Branding.Default,
            Order = 50
        });

        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(BrandingPermissions.Branding.Default);
    }
}
