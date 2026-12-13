using SufiChain.SufiPlatform.Branding.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Branding.Settings;

/// <summary>
/// Registers tenant-aware branding settings. All are <c>isInherited: true</c> so the
/// host/global value is the default and a per-tenant value overrides it for that tenant.
/// </summary>
public class BrandingSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                BrandingSettings.AppName,
                defaultValue: string.Empty,
                displayName: L("DisplayName:TenantBranding.AppName"),
                description: L("Description:TenantBranding.AppName"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.LocalizedAppNames,
                defaultValue: "{}",
                displayName: L("DisplayName:TenantBranding.LocalizedAppNames"),
                description: L("Description:TenantBranding.LocalizedAppNames"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.LocalizedLogoUrls,
                defaultValue: "{}",
                displayName: L("DisplayName:TenantBranding.LocalizedLogoUrls"),
                description: L("Description:TenantBranding.LocalizedLogoUrls"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.LocalizedLogoReverseUrls,
                defaultValue: "{}",
                displayName: L("DisplayName:TenantBranding.LocalizedLogoReverseUrls"),
                description: L("Description:TenantBranding.LocalizedLogoReverseUrls"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.LogoUrl,
                defaultValue: string.Empty,
                displayName: L("DisplayName:TenantBranding.LogoUrl"),
                description: L("Description:TenantBranding.LogoUrl"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.LogoReverseUrl,
                defaultValue: string.Empty,
                displayName: L("DisplayName:TenantBranding.LogoReverseUrl"),
                description: L("Description:TenantBranding.LogoReverseUrl"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.Favicon,
                defaultValue: string.Empty,
                displayName: L("DisplayName:TenantBranding.Favicon"),
                description: L("Description:TenantBranding.Favicon"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.Copyright,
                defaultValue: string.Empty,
                displayName: L("DisplayName:TenantBranding.Copyright"),
                description: L("Description:TenantBranding.Copyright"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.AccountWelcomeMessage,
                defaultValue: string.Empty,
                displayName: L("DisplayName:TenantBranding.AccountWelcomeMessage"),
                description: L("Description:TenantBranding.AccountWelcomeMessage"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.AccountBackgroundUrl,
                defaultValue: string.Empty,
                displayName: L("DisplayName:TenantBranding.AccountBackgroundUrl"),
                description: L("Description:TenantBranding.AccountBackgroundUrl"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.ThemeColor,
                defaultValue: string.Empty,
                displayName: L("DisplayName:TenantBranding.ThemeColor"),
                description: L("Description:TenantBranding.ThemeColor"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                BrandingSettings.PanelLayout,
                defaultValue: "DualSidebar",
                displayName: L("DisplayName:TenantBranding.PanelLayout"),
                description: L("Description:TenantBranding.PanelLayout"),
                isVisibleToClients: true,
                isInherited: true)
        );
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiBrandingResource>(name);
    }
}
