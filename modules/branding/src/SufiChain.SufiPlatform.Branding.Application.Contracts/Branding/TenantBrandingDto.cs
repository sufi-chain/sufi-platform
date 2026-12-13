namespace SufiChain.SufiPlatform.Branding.Branding;

/// <summary>
/// Resolved, effective branding for the current context (tenant or host fallback).
/// Empty values mean "use the host/layout default".
/// </summary>
public class TenantBrandingDto
{
    /// <summary>Display name. Empty string falls back to the host branding.</summary>
    public string AppName { get; set; } = string.Empty;

    /// <summary>Logo URL for light backgrounds.</summary>
    public string? LogoUrl { get; set; }

    /// <summary>Logo URL for dark backgrounds.</summary>
    public string? LogoReverseUrl { get; set; }

    /// <summary>Favicon URL.</summary>
    public string? Favicon { get; set; }

    /// <summary>Footer copyright text.</summary>
    public string? Copyright { get; set; }

    /// <summary>Account page supporting copy.</summary>
    public string? AccountWelcomeMessage { get; set; }

    /// <summary>Account layout visual panel background image URL.</summary>
    public string? AccountBackgroundUrl { get; set; }

    /// <summary>Optional accent/theme color.</summary>
    public string? ThemeColor { get; set; }

    /// <summary>/panel shell layout: DualSidebar, SideMenu, or TopMenu.</summary>
    public string PanelLayout { get; set; } = "DualSidebar";

    /// <summary>Whether a tenant is currently resolved.</summary>
    public bool HasTenant { get; set; }
}
