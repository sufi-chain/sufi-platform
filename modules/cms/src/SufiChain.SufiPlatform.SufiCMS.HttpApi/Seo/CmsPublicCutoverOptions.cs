namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>
/// Console cutover onto the public host. Disabled until an operator sets <see cref="Enabled"/>.
/// Renamed-path 301s stay for at least <see cref="MinimumRetentionDays"/> days. There is no job that deletes them.
/// </summary>
public sealed class CmsPublicCutoverOptions
{
    public const string SectionName = "SufiCMS:PublicCutover";

    public const int MinimumRetentionDays = 365;

    public bool Enabled { get; set; }

    public List<CmsPublicCutoverSite> Sites { get; set; } = new();

    public List<CmsPublicCutoverRename> RenamedPaths { get; set; } = new();
}

public sealed class CmsPublicCutoverSite
{
    public string ConsoleHost { get; set; } = "";

    public string PublicOrigin { get; set; } = "";
}

public sealed class CmsPublicCutoverRename
{
    public string From { get; set; } = "";

    public string To { get; set; } = "";
}
