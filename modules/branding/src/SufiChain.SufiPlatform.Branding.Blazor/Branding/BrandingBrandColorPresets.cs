namespace SufiChain.SufiPlatform.Branding.Blazor.Branding;

/// <summary>
/// Preset swatches aligned with Sufi Theme and SufiBlazor design tokens.
/// </summary>
public static class BrandingBrandColorPresets
{
    /// <summary>Sufi teal primary scale (light + dark accents).</summary>
    public static readonly string[] Primary =
    [
        "#0F766E", "#14B8A6", "#115E59", "#2DD4BF", "#CCFBF1", "#163A36"
    ];

    /// <summary>Sufi shell surfaces and secondary elevation.</summary>
    public static readonly string[] Surfaces =
    [
        "#160E23", "#1F172B", "#120A1C", "#5A546A", "#4C455C", "#3E364B"
    ];

    /// <summary>Neutrals used on Kom rails, panels, and page chrome.</summary>
    public static readonly string[] Neutrals =
    [
        "#FCFCFC", "#F0EFF2", "#B4B1BD", "#8B8797", "#6A6479", "#615C70"
    ];

    /// <summary>SufiBlazor semantic status colors (not brand-driven at runtime).</summary>
    public static readonly string[] Status =
    [
        "#16a34a", "#ca8a04", "#dc2626", "#0891b2",
        "#22c55e", "#eab308", "#ef4444", "#22d3ee"
    ];

    /// <summary>Full Kom/Sufi reference plate for theme color selection.</summary>
    public static readonly string[] All = Primary
        .Concat(Surfaces)
        .Concat(Neutrals)
        .Concat(Status)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}
