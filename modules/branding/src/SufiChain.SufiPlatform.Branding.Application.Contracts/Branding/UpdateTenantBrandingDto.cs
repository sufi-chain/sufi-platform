namespace SufiChain.SufiPlatform.Branding.Branding;

/// <summary>
/// Payload to update tenant branding. Null/empty values clear the setting for the
/// current context (falling back to the inherited/host value).
/// </summary>
public class UpdateTenantBrandingDto
{
    public string? AppName { get; set; }
    public string? LogoUrl { get; set; }
    public string? LogoReverseUrl { get; set; }
    public string? Favicon { get; set; }
    public string? Copyright { get; set; }
    public string? AccountWelcomeMessage { get; set; }
    public string? AccountBackgroundUrl { get; set; }
    public string? ThemeColor { get; set; }

    public string? PanelLayout { get; set; }
}
