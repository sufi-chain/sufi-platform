namespace SufiChain.SufiPlatform.Branding.Blazor.Branding;

/// <summary>
/// Catalog of color tokens shipped by SufiBlazor (<c>sufiblazor.css</c>) and Sufi Theme (<c>sufi-theme.css</c>).
/// Tokens marked <see cref="DesignTokenDefinition.BrandDriven"/> are recomputed from the tenant theme color.
/// </summary>
public static class BrandingDesignTokenCatalog
{
    public static IReadOnlyList<DesignTokenDefinition> All =>
        [..SufiBlazorTokens, ..SufiThemeTokens];

    public static IEnumerable<DesignTokenDefinition> BrandDriven =>
        All.Where(t => t.BrandDriven);

    /// <summary>SufiBlazor semantic color and alias tokens.</summary>
    public static IReadOnlyList<DesignTokenDefinition> SufiBlazorTokens { get; } =
    [
        // Primary
        new("--sb-color-primary", "SufiBlazor", "Primary", "Main brand / action color.", true),
        new("--sb-color-primary-hover", "SufiBlazor", "Primary", "Primary hover state.", true),
        new("--sb-color-primary-active", "SufiBlazor", "Primary", "Primary pressed state.", true),
        new("--sb-color-primary-50", "SufiBlazor", "Primary", "Primary subtle background (8% alpha).", true),
        new("--sb-color-primary-100", "SufiBlazor", "Primary", "Primary tinted surface.", true),
        new("--sb-color-primary-light", "SufiBlazor", "Primary", "Primary light container.", true),
        new("--sb-color-on-primary", "SufiBlazor", "Primary", "Text/icon on primary surfaces.", true),

        // Secondary
        new("--sb-color-secondary", "SufiBlazor", "Secondary", "Secondary actions and muted chrome.", true),
        new("--sb-color-secondary-hover", "SufiBlazor", "Secondary", "Secondary hover state.", true),
        new("--sb-color-secondary-active", "SufiBlazor", "Secondary", "Secondary pressed state.", true),
        new("--sb-color-secondary-50", "SufiBlazor", "Secondary", "Secondary subtle background.", true),
        new("--sb-color-secondary-100", "SufiBlazor", "Secondary", "Secondary tinted surface.", true),
        new("--sb-color-secondary-light", "SufiBlazor", "Secondary", "Secondary light container.", true),
        new("--sb-color-on-secondary", "SufiBlazor", "Secondary", "Text/icon on secondary surfaces.", true),

        // Semantic status (fixed — not brand-driven)
        new("--sb-color-success", "SufiBlazor", "Status", "Success actions and indicators.", false),
        new("--sb-color-success-hover", "SufiBlazor", "Status", "Success hover.", false),
        new("--sb-color-success-50", "SufiBlazor", "Status", "Success subtle background.", false),
        new("--sb-color-success-100", "SufiBlazor", "Status", "Success tinted surface.", false),
        new("--sb-color-success-light", "SufiBlazor", "Status", "Success light container.", false),
        new("--sb-color-on-success", "SufiBlazor", "Status", "Text on success surfaces.", false),

        new("--sb-color-warning", "SufiBlazor", "Status", "Warning actions and indicators.", false),
        new("--sb-color-warning-hover", "SufiBlazor", "Status", "Warning hover.", false),
        new("--sb-color-warning-50", "SufiBlazor", "Status", "Warning subtle background.", false),
        new("--sb-color-warning-100", "SufiBlazor", "Status", "Warning tinted surface.", false),
        new("--sb-color-warning-light", "SufiBlazor", "Status", "Warning light container.", false),
        new("--sb-color-on-warning", "SufiBlazor", "Status", "Text on warning surfaces.", false),

        new("--sb-color-danger", "SufiBlazor", "Status", "Danger / error actions.", false),
        new("--sb-color-danger-hover", "SufiBlazor", "Status", "Danger hover.", false),
        new("--sb-color-danger-50", "SufiBlazor", "Status", "Danger subtle background.", false),
        new("--sb-color-danger-100", "SufiBlazor", "Status", "Danger tinted surface.", false),
        new("--sb-color-danger-light", "SufiBlazor", "Status", "Danger light container.", false),
        new("--sb-color-on-danger", "SufiBlazor", "Status", "Text on danger surfaces.", false),

        new("--sb-color-info", "SufiBlazor", "Status", "Informational actions.", false),
        new("--sb-color-info-hover", "SufiBlazor", "Status", "Info hover.", false),
        new("--sb-color-info-50", "SufiBlazor", "Status", "Info subtle background.", false),
        new("--sb-color-info-100", "SufiBlazor", "Status", "Info tinted surface.", false),
        new("--sb-color-info-light", "SufiBlazor", "Status", "Info light container.", false),
        new("--sb-color-on-info", "SufiBlazor", "Status", "Text on info surfaces.", false),

        // Surfaces & layout
        new("--sb-color-white", "SufiBlazor", "Surface", "Pure white.", false),
        new("--sb-color-surface", "SufiBlazor", "Surface", "Default card/panel surface.", false),
        new("--sb-color-surface-variant", "SufiBlazor", "Surface", "Alternate surface elevation.", false),
        new("--sb-color-surface-muted", "SufiBlazor", "Surface", "Recessed/muted surface well.", false),
        new("--sb-color-surface-secondary", "SufiBlazor", "Surface", "Secondary surface / editor wells.", false),
        new("--sb-color-surface-default", "SufiBlazor", "Surface", "CMS/default surface alias.", false),
        new("--sb-color-surface-raised", "SufiBlazor", "Surface", "Raised surface alias.", false),
        new("--sb-color-surface-subtle", "SufiBlazor", "Surface", "Subtle surface alias.", false),
        new("--sb-surface-muted", "SufiBlazor", "Surface", "Shorthand muted surface alias.", false),
        new("--sb-color-background", "SufiBlazor", "Surface", "Page/content background.", false),
        new("--sb-color-border", "SufiBlazor", "Surface", "Default border.", false),
        new("--sb-color-border-subtle", "SufiBlazor", "Surface", "Subtle divider/border alias.", false),
        new("--sb-color-border-strong", "SufiBlazor", "Surface", "Emphasized border.", false),
        new("--sb-color-sidebar-dark", "SufiBlazor", "Surface", "Dark sidebar shell background.", true),
        new("--sb-color-surface-hover", "SufiBlazor", "Surface", "Hover overlay on surfaces.", false),
        new("--sb-color-primary-subtle", "SufiBlazor", "Primary", "Selected/tinted primary wash.", true),
        new("--sb-color-primary-soft", "SufiBlazor", "Primary", "Soft primary fill for chips/events.", true),
        new("--sb-color-primary-text", "SufiBlazor", "Primary", "Readable text on soft primary fills.", true),
        new("--sb-color-primary-alpha", "SufiBlazor", "Primary", "Primary alpha for focus/glows.", true),
        new("--sb-color-gray-700", "SufiBlazor", "Surface", "Gray scale reference.", false),
        new("--sb-color-gray-900", "SufiBlazor", "Surface", "Gray scale reference.", false),
        new("--sb-color-page", "SufiBlazor", "Surface", "Outer page chrome gradient (Sufi dark).", true),

        // Text
        new("--sb-color-text", "SufiBlazor", "Text", "Primary body text.", false),
        new("--sb-color-text-primary", "SufiBlazor", "Text", "Alias of primary body text.", false),
        new("--sb-color-text-white", "SufiBlazor", "Text", "Text on dark backgrounds.", false),
        new("--sb-color-text-secondary", "SufiBlazor", "Text", "Secondary text.", false),
        new("--sb-color-text-muted", "SufiBlazor", "Text", "Muted/placeholder text.", false),
        new("--sb-color-text-disabled", "SufiBlazor", "Text", "Disabled text.", false),
        new("--sb-color-error", "SufiBlazor", "Status", "Alias of danger/error.", false),

        // Compatibility aliases
        new("--sb-primary", "SufiBlazor", "Alias", "Alias of --sb-color-primary.", true),
        new("--sb-primary-light", "SufiBlazor", "Alias", "Alias of --sb-color-primary-light.", true),
        new("--sb-primary-dark", "SufiBlazor", "Alias", "Alias of primary hover/dark variant.", true),
        new("--sb-primary-container", "SufiBlazor", "Alias", "Primary container surface.", true),
        new("--sb-border-color", "SufiBlazor", "Alias", "Alias of --sb-color-border.", false),
        new("--sb-bg-subtle", "SufiBlazor", "Alias", "Alias of --sb-color-surface-variant.", false),
        new("--sb-hover-bg", "SufiBlazor", "Alias", "Alias of --sb-color-surface-hover.", false),
        new("--sb-text-muted", "SufiBlazor", "Alias", "Alias of --sb-color-text-muted.", false),
        new("--sb-bg", "SufiBlazor", "Alias", "Alias of --sb-color-surface.", false),
        new("--sb-surface", "SufiBlazor", "Alias", "Alias of --sb-color-surface.", false),
        new("--sb-surface-variant", "SufiBlazor", "Alias", "Alias of --sb-color-surface-variant.", false),
        new("--sb-on-surface", "SufiBlazor", "Alias", "Alias of --sb-color-text.", false),
        new("--sb-on-surface-variant", "SufiBlazor", "Alias", "Alias of --sb-color-text-secondary.", false),
        new("--sb-outline", "SufiBlazor", "Alias", "Alias of --sb-color-border.", false),
        new("--sb-outline-variant", "SufiBlazor", "Alias", "Alias of --sb-color-border.", false),
        new("--sb-error", "SufiBlazor", "Alias", "Alias of --sb-color-danger.", false),

        // Focus
        new("--sb-focus-ring-color", "SufiBlazor", "Focus", "Focus ring color.", true),
        new("--sb-focus-ring-width", "SufiBlazor", "Focus", "Focus ring width.", false),
        new("--sb-focus-ring-offset", "SufiBlazor", "Focus", "Focus ring offset.", false),
    ];

    /// <summary>Sufi Theme layout shell tokens.</summary>
    public static IReadOnlyList<DesignTokenDefinition> SufiThemeTokens { get; } =
    [
        new("--sufi-color-rail", "SufiTheme", "Sufi Shell", "Dual-sidebar icon rail background.", true),
        new("--sufi-color-rail-text", "SufiTheme", "Sufi Shell", "Rail icon/text color.", false),
        new("--sufi-color-rail-hover", "SufiTheme", "Sufi Shell", "Rail item hover.", true),
        new("--sufi-color-rail-active", "SufiTheme", "Sufi Shell", "Rail active item tint.", true),
        new("--sufi-color-rail-active-text", "SufiTheme", "Sufi Shell", "Rail active label color.", false),

        new("--sufi-color-panel", "SufiTheme", "Sufi Shell", "Expand panel / nav column.", true),
        new("--sufi-color-panel-text", "SufiTheme", "Sufi Shell", "Panel primary text.", false),
        new("--sufi-color-panel-text-muted", "SufiTheme", "Sufi Shell", "Panel muted text.", false),
        new("--sufi-color-panel-border", "SufiTheme", "Sufi Shell", "Panel divider/border.", true),
        new("--sufi-color-panel-hover", "SufiTheme", "Sufi Shell", "Panel item hover.", true),
        new("--sufi-color-panel-active", "SufiTheme", "Sufi Shell", "Panel active item tint.", true),
        new("--sufi-color-tooltip", "SufiTheme", "Sufi Shell", "Tooltip surface.", true),

        new("--sufi-icon-rail-active", "SufiTheme", "Sufi Shell", "Active icon rail accent.", true),

        new("--sufi-sidebar-width", "SufiTheme", "Sufi Layout", "Icon rail width.", false),
        new("--sufi-expand-panel-width", "SufiTheme", "Sufi Layout", "Expand panel width.", false),
        new("--sufi-sidebar-content-gap", "SufiTheme", "Sufi Layout", "Gap between sidebar and content.", false),
        new("--sufi-footer-height", "SufiTheme", "Sufi Layout", "Inline footer height.", false),
        new("--sufi-icon-rail-width", "SufiTheme", "Sufi Layout", "Icon rail width alias.", false),
        new("--sufi-icon-rail-bg", "SufiTheme", "Sufi Layout", "Icon rail background.", false),
        new("--sufi-icon-rail-text", "SufiTheme", "Sufi Layout", "Icon rail text (alias).", false),
        new("--sufi-icon-rail-hover", "SufiTheme", "Sufi Layout", "Icon rail hover (alias).", false),
    ];
}

/// <summary>Metadata for a design-system CSS custom property.</summary>
/// <param name="CssVariable">Token name including leading <c>--</c>.</param>
/// <param name="Source">Owning package: SufiBlazor or SufiTheme.</param>
/// <param name="Category">Grouping for documentation.</param>
/// <param name="Description">Human-readable purpose.</param>
/// <param name="BrandDriven">When true, recomputed from tenant theme color.</param>
public sealed record DesignTokenDefinition(
    string CssVariable,
    string Source,
    string Category,
    string Description,
    bool BrandDriven);
