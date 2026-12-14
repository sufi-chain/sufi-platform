namespace SufiChain.SufiPlatform.SufiCMS.Pages;

/// <summary>
/// One CMS page list row without the draft or published HTML, CSS, or script.
/// The list query projects this so a page of results does not load every variant body.
/// </summary>
public class PageListSummary
{
    public Guid Id { get; set; }

    public PageKind Kind { get; set; }

    public string Slug { get; set; } = string.Empty;

    public PageStatus Status { get; set; }

    public string DefaultCulture { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public List<PageListVariantBit> Variants { get; set; } = new();

    public bool HasUnpublishedChanges { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime? ScheduledAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public bool IsSectionTemplate { get; set; }

    public bool ShowInNavigation { get; set; }

    public Guid? EditLockUserId { get; set; }

    public DateTime? EditLockExpiresAt { get; set; }

    public DateTime LastModificationTime { get; set; }

    public static string ChooseTitle(string slug, string? defaultCulture, IEnumerable<PageListVariantBit> variants)
    {
        var list = variants as IReadOnlyList<PageListVariantBit> ?? variants.ToList();
        var match = list.FirstOrDefault(variant =>
            string.Equals(variant.Culture, defaultCulture, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(match?.Title))
        {
            return match!.Title;
        }

        var any = list.FirstOrDefault(variant => !string.IsNullOrWhiteSpace(variant.Title));
        return string.IsNullOrWhiteSpace(any?.Title) ? slug : any!.Title;
    }
}

public class PageListVariantBit
{
    public string Culture { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public PageReviewStatus ReviewStatus { get; set; }
}
