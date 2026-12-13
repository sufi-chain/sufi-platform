namespace SufiChain.SufiPlatform.SufiCMS.Transfer;

/// <summary>Serialized shape of <c>manifest.json</c> in site export packages and starter sites.</summary>
public class CmsSitePackage
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public string? Name { get; set; }
    public string? Description { get; set; }
    public DateTime ExportedAt { get; set; }
    public CmsSitePackageSite Site { get; set; } = new();
    public List<CmsSitePackagePage> Pages { get; set; } = new();
    public List<CmsSitePackageMedia> Media { get; set; } = new();
}

public class CmsSitePackageSite
{
    public string? DesignTokens { get; set; }
    public string? DesignNotes { get; set; }
    public bool AllowPageLevelStyles { get; set; }
    public string? Css { get; set; }
    public string? Js { get; set; }
    public List<string> ExternalStylesheets { get; set; } = new();
    public List<string> ExternalScripts { get; set; } = new();
    public string? DefaultCulture { get; set; }
    public List<string> Cultures { get; set; } = new();
    public string? HeaderSlug { get; set; }
    public string? FooterSlug { get; set; }
    public string? NotFoundSlug { get; set; }
}

public class CmsSitePackagePage
{
    public PageKind Kind { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? DefaultCulture { get; set; }
    public string? TemplateSlug { get; set; }
    public bool IsSectionTemplate { get; set; }
    public bool ShowInNavigation { get; set; }
    public int NavigationOrder { get; set; }
    public bool ShowBreadcrumb { get; set; }
    public List<CmsSitePackageVariant> Variants { get; set; } = new();
}

public class CmsSitePackageVariant
{
    public string Culture { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public string Html { get; set; } = string.Empty;
    public string? Css { get; set; }
    public string? Js { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public bool NoIndex { get; set; }
    public Guid? CoverImageFileId { get; set; }
    public Guid? OgImageFileId { get; set; }
}

public class CmsSitePackageMedia
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public string? Alt { get; set; }
    public string Entry { get; set; } = string.Empty;
}
