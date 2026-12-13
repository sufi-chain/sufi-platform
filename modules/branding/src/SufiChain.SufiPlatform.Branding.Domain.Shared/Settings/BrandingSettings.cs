namespace SufiChain.SufiPlatform.Branding.Settings;

/// <summary>
/// Setting names for tenant-aware branding. All settings are tenant-inherited
/// (host/global value acts as the default; a per-tenant value overrides it).
/// </summary>
public static class BrandingSettings
{
    public const string GroupName = "TenantBranding";

    /// <summary>
    /// Display name of the application/tenant. Falls back to host branding when unset.
    /// </summary>
    public const string AppName = GroupName + ".AppName";

    /// <summary>JSON object of culture code to platform name. Missing cultures fall back to the site default, never to a hardcoded fa.</summary>
    public const string LocalizedAppNames = GroupName + ".LocalizedAppNames";

    /// <summary>JSON object of culture code to light-background logo URL.</summary>
    public const string LocalizedLogoUrls = GroupName + ".LocalizedLogoUrls";

    /// <summary>JSON object of culture code to dark-background logo URL.</summary>
    public const string LocalizedLogoReverseUrls = GroupName + ".LocalizedLogoReverseUrls";

    /// <summary>
    /// URL of the logo image for light backgrounds (e.g. picked from File Manager gallery).
    /// </summary>
    public const string LogoUrl = GroupName + ".LogoUrl";

    /// <summary>
    /// URL of the logo image for dark backgrounds.
    /// </summary>
    public const string LogoReverseUrl = GroupName + ".LogoReverseUrl";

    /// <summary>
    /// Favicon URL for the tenant.
    /// </summary>
    public const string Favicon = GroupName + ".Favicon";

    /// <summary>
    /// Footer copyright text. Falls back to the layout default when empty.
    /// </summary>
    public const string Copyright = GroupName + ".Copyright";

    /// <summary>
    /// Supporting copy on account/login pages. Falls back to the host welcome message when empty.
    /// </summary>
    public const string AccountWelcomeMessage = GroupName + ".AccountWelcomeMessage";

    /// <summary>
    /// Background image URL for the account layout visual panel (login/register).
    /// </summary>
    public const string AccountBackgroundUrl = GroupName + ".AccountBackgroundUrl";

    /// <summary>
    /// Optional primary/accent theme color (e.g. "#2563eb") for the tenant.
    /// </summary>
    public const string ThemeColor = GroupName + ".ThemeColor";

    /// <summary>
    /// /panel shell layout. Allowed values: DualSidebar, SideMenu, TopMenu.
    /// </summary>
    public const string PanelLayout = GroupName + ".PanelLayout";
}
