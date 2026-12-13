using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Branding.Settings;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCMS.Site;

/// <summary>Reads the effective (tenant, else host) Branding identity for public output.</summary>
public class CmsSiteIdentityProvider : ITransientDependency
{
    protected ISettingProvider SettingProvider { get; }
    protected ISettingDefinitionManager SettingDefinitionManager { get; }
    protected IStringLocalizer<SufiCMSResource> Localizer { get; }

    public CmsSiteIdentityProvider(
        ISettingProvider settingProvider,
        ISettingDefinitionManager settingDefinitionManager,
        IStringLocalizer<SufiCMSResource> localizer)
    {
        SettingProvider = settingProvider;
        SettingDefinitionManager = settingDefinitionManager;
        Localizer = localizer;
    }

    public virtual Task<CmsSiteIdentityDto> GetAsync() => GetAsync(null, null);

    public virtual async Task<CmsSiteIdentityDto> GetAsync(string? culture, string? defaultCulture)
    {
        var baseline = await ReadBaselineAsync();
        var names = CmsCultureBranding.Resolve(culture, defaultCulture, CmsCultureBranding.ParseMap(await ReadOptionalAsync(BrandingSettings.LocalizedAppNames)), baseline.Name);
        var name = names.Value ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name) && await SettingDefinitionManager.GetOrNullAsync(BrandingSettings.AppName) != null)
        {
            name = VisibleName(null, culture, defaultCulture);
        }
        var logos = CmsCultureBranding.Resolve(culture, defaultCulture, CmsCultureBranding.ParseMap(await ReadOptionalAsync(BrandingSettings.LocalizedLogoUrls)), baseline.LogoUrl);
        var reverse = CmsCultureBranding.Resolve(culture, defaultCulture, CmsCultureBranding.ParseMap(await ReadOptionalAsync(BrandingSettings.LocalizedLogoReverseUrls)), baseline.LogoReverseUrl);
        return new CmsSiteIdentityDto
        {
            Culture = string.IsNullOrWhiteSpace(culture) ? defaultCulture ?? string.Empty : culture.Trim(),
            Name = name,
            LogoUrl = logos.Value,
            LogoReverseUrl = reverse.Value,
            FaviconUrl = baseline.FaviconUrl,
            Copyright = baseline.Copyright,
            ThemeColor = baseline.ThemeColor,
            UsedDefaultCultureFallback = names.UsedDefaultCultureFallback || logos.UsedDefaultCultureFallback || reverse.UsedDefaultCultureFallback
        };
    }

    public virtual async Task<string> GetFingerprintAsync()
    {
        if (await SettingDefinitionManager.GetOrNullAsync(BrandingSettings.AppName) == null)
        {
            return string.Empty;
        }

        var parts = new[]
        {
            await SettingProvider.GetOrNullAsync(BrandingSettings.AppName),
            await SettingProvider.GetOrNullAsync(BrandingSettings.LogoUrl),
            await SettingProvider.GetOrNullAsync(BrandingSettings.LogoReverseUrl),
            await SettingProvider.GetOrNullAsync(BrandingSettings.Favicon),
            await ReadOptionalAsync(BrandingSettings.LocalizedAppNames),
            await ReadOptionalAsync(BrandingSettings.LocalizedLogoUrls),
            await ReadOptionalAsync(BrandingSettings.LocalizedLogoReverseUrls)
        };
        return string.Join('\u0001', parts.Select(part => part ?? string.Empty));
    }

    /// <summary>
    /// An unset branding name uses the same public fallback the header shows, in the requested culture.
    /// A configured name is left unchanged.
    /// </summary>
    protected virtual string VisibleName(string? configured, string? culture, string? defaultCulture)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        var selected = string.IsNullOrWhiteSpace(culture) ? defaultCulture : culture;
        if (string.IsNullOrWhiteSpace(selected))
        {
            selected = "en";
        }

        using (CultureHelper.Use(selected))
        {
            var localized = Localizer["Public:BrandName"];
            return CmsPublicChrome.VisibleBrandName(null, localized.ResourceNotFound ? null : localized.Value);
        }
    }

    protected virtual async Task<CmsSiteIdentityDto> ReadBaselineAsync()
    {
        // Branding is optional for API-only hosts; undefined settings would throw.
        if (await SettingDefinitionManager.GetOrNullAsync(BrandingSettings.AppName) == null)
        {
            return new CmsSiteIdentityDto();
        }

        return new CmsSiteIdentityDto
        {
            Name = await SettingProvider.GetOrNullAsync(BrandingSettings.AppName) ?? string.Empty,
            LogoUrl = await SettingProvider.GetOrNullAsync(BrandingSettings.LogoUrl),
            LogoReverseUrl = await SettingProvider.GetOrNullAsync(BrandingSettings.LogoReverseUrl),
            FaviconUrl = await SettingProvider.GetOrNullAsync(BrandingSettings.Favicon),
            Copyright = await SettingProvider.GetOrNullAsync(BrandingSettings.Copyright),
            ThemeColor = await SettingProvider.GetOrNullAsync(BrandingSettings.ThemeColor)
        };
    }

    protected virtual async Task<string?> ReadOptionalAsync(string name)
    {
        if (await SettingDefinitionManager.GetOrNullAsync(name) == null)
        {
            return null;
        }

        return await SettingProvider.GetOrNullAsync(name);
    }
}
