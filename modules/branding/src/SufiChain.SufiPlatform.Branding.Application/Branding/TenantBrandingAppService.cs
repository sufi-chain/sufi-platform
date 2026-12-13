using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.Branding.Localization;
using SufiChain.SufiPlatform.Branding.Permissions;
using SufiChain.SufiPlatform.Branding.Settings;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using SufiSettingManager = SufiChain.SufiPlatform.Settings.ISettingManager;

namespace SufiChain.SufiPlatform.Branding.Branding;

/// <summary>
/// Reads/writes tenant-aware branding resolved from ABP settings. Reads return the
/// effective value (tenant override, else inherited global/host default). Writes set the
/// value for the current tenant, or globally when running on the host.
/// </summary>
[Authorize(BrandingPermissions.Branding.Default)]
public class TenantBrandingAppService : SufiApplicationService, ITenantBrandingAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly SufiSettingManager _settingManager;
    private readonly ICurrentTenant _currentTenant;

    public TenantBrandingAppService(
        ISettingProvider settingProvider,
        SufiSettingManager settingManager,
        ICurrentTenant currentTenant)
    {
        _settingProvider = settingProvider;
        _settingManager = settingManager;
        _currentTenant = currentTenant;
        LocalizationResource = typeof(SufiBrandingResource);
    }

    public virtual async Task<TenantBrandingDto> GetAsync()
    {
        // One provider pass for every branding key. Nine parallel GetOrNullAsync calls each
        // missed the cache and reloaded the whole setting catalog.
        var names = new[]
        {
            BrandingSettings.AppName,
            BrandingSettings.LogoUrl,
            BrandingSettings.LogoReverseUrl,
            BrandingSettings.Favicon,
            BrandingSettings.Copyright,
            BrandingSettings.AccountWelcomeMessage,
            BrandingSettings.AccountBackgroundUrl,
            BrandingSettings.ThemeColor,
            BrandingSettings.PanelLayout
        };
        var values = await _settingProvider.GetAllAsync(names);
        string? Value(string name) => values.FirstOrDefault(value => value.Name == name)?.Value;

        return new TenantBrandingDto
        {
            AppName = Value(BrandingSettings.AppName) ?? string.Empty,
            LogoUrl = Value(BrandingSettings.LogoUrl),
            LogoReverseUrl = Value(BrandingSettings.LogoReverseUrl),
            Favicon = Value(BrandingSettings.Favicon),
            Copyright = Value(BrandingSettings.Copyright),
            AccountWelcomeMessage = Value(BrandingSettings.AccountWelcomeMessage),
            AccountBackgroundUrl = Value(BrandingSettings.AccountBackgroundUrl),
            ThemeColor = Value(BrandingSettings.ThemeColor),
            PanelLayout = NormalizePanelLayout(Value(BrandingSettings.PanelLayout)),
            HasTenant = _currentTenant.Id.HasValue
        };
    }

    public virtual async Task UpdateAsync(UpdateTenantBrandingDto input)
    {
        await SetAsync(BrandingSettings.AppName, input.AppName);
        await SetAsync(BrandingSettings.LogoUrl, input.LogoUrl);
        await SetAsync(BrandingSettings.LogoReverseUrl, input.LogoReverseUrl);
        await SetAsync(BrandingSettings.Favicon, input.Favicon);
        await SetAsync(BrandingSettings.Copyright, input.Copyright);
        await SetAsync(BrandingSettings.AccountWelcomeMessage, input.AccountWelcomeMessage);
        await SetAsync(BrandingSettings.AccountBackgroundUrl, input.AccountBackgroundUrl);
        if (!string.IsNullOrWhiteSpace(input.ThemeColor) && !BrandingThemeColor.IsHex(input.ThemeColor.Trim()))
        {
            BrandingThemeColor.RejectInvalid(input.ThemeColor, L["ThemeColor:Invalid"]);
        }

        await SetAsync(BrandingSettings.ThemeColor, input.ThemeColor);
        await SetAsync(BrandingSettings.PanelLayout, NormalizePanelLayout(input.PanelLayout));
    }

    internal static string NormalizePanelLayout(string? value)
    {
        if (string.Equals(value, "SideMenu", StringComparison.OrdinalIgnoreCase))
        {
            return "SideMenu";
        }

        if (string.Equals(value, "TopMenu", StringComparison.OrdinalIgnoreCase))
        {
            return "TopMenu";
        }

        return "DualSidebar";
    }

    private async Task SetAsync(string name, string? value)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        await _settingManager.SetForTenantOrGlobalAsync(_currentTenant.Id, name, normalized);
    }
}
