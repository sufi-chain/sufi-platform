namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// Describes one tab on the unified per-project settings page.
/// Module Blazor projects register these via <see cref="IProjectSettingsTabContributor"/>.
/// </summary>
public class ProjectSettingsTabDefinition
{
    public string Id { get; set; } = string.Empty;

    public string TitleLocalizationKey { get; set; } = string.Empty;

    /// <summary>Short rail label. Empty uses <see cref="TitleLocalizationKey"/>.</summary>
    public string RailLabelLocalizationKey { get; set; } = string.Empty;

    /// <summary>Registered icon name. A section without an icon is not shown.</summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>Optional permission policy name. Tab hidden when not granted.</summary>
    public string? Permission { get; set; }

    /// <summary>
    /// When set, tab is visible when any listed permission is granted.
    /// Ignored when <see cref="Permission"/> is set.
    /// </summary>
    public string[]? AnyPermissions { get; set; }

    /// <summary>
    /// Optional feature name (e.g. <c>SufiHelpDesk.Ticketing</c>).
    /// When the edition turns it off, the section stays in the rail and <see cref="DisabledByEdition"/> is set.
    /// </summary>
    public string? Feature { get; set; }

    /// <summary>
    /// The edition turned <see cref="Feature"/> off. The rail shows the section as disabled.
    /// A missing permission leaves this false and omits the section.
    /// </summary>
    public bool DisabledByEdition { get; set; }

    /// <summary>Blazor component type rendered when the tab is active. Must accept a <c>ProjectId</c> parameter.</summary>
    public Type ComponentType { get; set; } = default!;

    public int Order { get; set; } = 100;
}
