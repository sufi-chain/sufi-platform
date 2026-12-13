using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

/// <summary>
/// Per-culture content of a <see cref="Page"/>: draft and published HTML/CSS/JS, SEO fields and review state.
/// </summary>
public class PageVariant : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid PageId { get; protected set; }
    public string Culture { get; protected set; } = string.Empty;
    public string Title { get; protected set; } = string.Empty;
    public string? Excerpt { get; protected set; }
    public Guid? CoverImageFileId { get; protected set; }
    public string? PublishedExcerpt { get; protected set; }
    public Guid? PublishedCoverImageFileId { get; protected set; }

    public string DraftHtml { get; protected set; } = string.Empty;

    /// <summary>Page stylesheet. Saving it copies the authored sheet, including font, direction, and left/right, onto the other languages.</summary>
    public string? DraftCss { get; protected set; }

    /// <summary>Page script. The same script is stored on every language of the page.</summary>
    public string? DraftJs { get; protected set; }
    public DateTime? DraftUpdatedAt { get; protected set; }

    public string? PublishedHtml { get; protected set; }
    public string? PublishedCss { get; protected set; }
    public string? PublishedJs { get; protected set; }
    public string? PublishedHash { get; protected set; }
    public string? PublishedTitle { get; protected set; }
    public DateTime? PublishedAt { get; protected set; }
    public bool IsPublished { get; protected set; }

    public string? MetaTitle { get; protected set; }
    public string? MetaDescription { get; protected set; }
    public Guid? OgImageFileId { get; protected set; }
    public string? CanonicalUrl { get; protected set; }
    public bool NoIndex { get; protected set; }
    public string? PublishedMetaTitle { get; protected set; }
    public string? PublishedMetaDescription { get; protected set; }
    public Guid? PublishedOgImageFileId { get; protected set; }
    public string? PublishedCanonicalUrl { get; protected set; }
    public bool PublishedNoIndex { get; protected set; }

    public PageReviewStatus ReviewStatus { get; protected set; }
    public string? ReviewNote { get; protected set; }

    public string? SourceCulture { get; protected set; }
    public string? SourceHashAtTranslation { get; protected set; }

    protected PageVariant() { }

    public PageVariant(Guid id, Guid pageId, string culture, string title, Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        PageId = pageId;
        Culture = Check.NotNullOrWhiteSpace(culture, nameof(culture), CMSConsts.MaxCultureLength).Trim();
        SetTitle(title);
    }

    public virtual void SetTitle(string title)
    {
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), CMSConsts.MaxTitleLength).Trim();
    }

    /// <summary>
    /// Replaces a title that is still the untranslated seed key. Edited titles are left as stored.
    /// </summary>
    public virtual bool ReplaceUntranslatedSeedTitle(string rawKey, string localizedTitle)
    {
        if (string.IsNullOrWhiteSpace(localizedTitle) || string.Equals(localizedTitle, rawKey, StringComparison.Ordinal))
        {
            return false;
        }

        var changed = false;
        if (string.Equals(Title, rawKey, StringComparison.Ordinal))
        {
            SetTitle(localizedTitle);
            changed = true;
        }

        if (string.Equals(PublishedTitle, rawKey, StringComparison.Ordinal))
        {
            PublishedTitle = Check.NotNullOrWhiteSpace(localizedTitle, nameof(localizedTitle), CMSConsts.MaxTitleLength).Trim();
            changed = true;
        }

        return changed;
    }

    public virtual void SetSummary(string? excerpt, Guid? coverImageFileId)
    {
        Excerpt = Check.Length(excerpt?.Trim(), nameof(excerpt), CMSConsts.MaxExcerptLength);
        CoverImageFileId = coverImageFileId;
    }

    public virtual void SetDraft(string html, string? css, string? js, DateTime now)
    {
        DraftHtml = Check.Length(html ?? string.Empty, nameof(html), CMSConsts.MaxHtmlLength) ?? string.Empty;
        DraftCss = Check.Length(css, nameof(css), CMSConsts.MaxCssLength);
        DraftJs = Check.Length(js, nameof(js), CMSConsts.MaxJsLength);
        DraftUpdatedAt = now;
    }

    public virtual void SetDraftHtml(string html, DateTime now) => SetDraft(html, DraftCss, DraftJs, now);

    public virtual void SetSeo(string? metaTitle, string? metaDescription, Guid? ogImageFileId, string? canonicalUrl, bool noIndex)
    {
        MetaTitle = Check.Length(metaTitle?.Trim(), nameof(metaTitle), CMSConsts.MaxTitleLength);
        MetaDescription = Check.Length(metaDescription?.Trim(), nameof(metaDescription), CMSConsts.MaxMetaDescriptionLength);
        OgImageFileId = ogImageFileId;
        CanonicalUrl = Check.Length(canonicalUrl?.Trim(), nameof(canonicalUrl), CMSConsts.MaxUrlLength);
        NoIndex = noIndex;
    }

    public string? ExcerptFor(bool draft) => draft ? Excerpt : PublishedExcerpt;

    public Guid? CoverImageFileIdFor(bool draft) => draft ? CoverImageFileId : PublishedCoverImageFileId;

    public string? MetaTitleFor(bool draft) => draft ? MetaTitle : PublishedMetaTitle;

    public string? MetaDescriptionFor(bool draft) => draft ? MetaDescription : PublishedMetaDescription;

    public Guid? OgImageFileIdFor(bool draft) => draft ? OgImageFileId : PublishedOgImageFileId;

    public string? CanonicalUrlFor(bool draft) => draft ? CanonicalUrl : PublishedCanonicalUrl;

    public bool NoIndexFor(bool draft) => draft ? NoIndex : PublishedNoIndex;

    public virtual bool DraftScriptDiffersFromPublished()
    {
        return !string.Equals(Normalize(DraftJs), Normalize(PublishedJs), StringComparison.Ordinal);
    }

    public virtual bool HasUnpublishedChanges()
    {
        return !IsPublished
               || !string.Equals(DraftHtml, PublishedHtml, StringComparison.Ordinal)
               || !string.Equals(Normalize(DraftCss), Normalize(PublishedCss), StringComparison.Ordinal)
               || DraftScriptDiffersFromPublished()
               || !string.Equals(Title, PublishedTitle, StringComparison.Ordinal)
               || !string.Equals(Normalize(Excerpt), Normalize(PublishedExcerpt), StringComparison.Ordinal)
               || CoverImageFileId != PublishedCoverImageFileId
               || !string.Equals(Normalize(MetaTitle), Normalize(PublishedMetaTitle), StringComparison.Ordinal)
               || !string.Equals(Normalize(MetaDescription), Normalize(PublishedMetaDescription), StringComparison.Ordinal)
               || OgImageFileId != PublishedOgImageFileId
               || !string.Equals(Normalize(CanonicalUrl), Normalize(PublishedCanonicalUrl), StringComparison.Ordinal)
               || NoIndex != PublishedNoIndex;
    }

    public virtual void Publish(string hash, DateTime now)
    {
        PublishedHtml = DraftHtml;
        PublishedCss = DraftCss;
        PublishedJs = DraftJs;
        PublishedTitle = Title;
        PublishedExcerpt = Excerpt;
        PublishedCoverImageFileId = CoverImageFileId;
        PublishedMetaTitle = MetaTitle;
        PublishedMetaDescription = MetaDescription;
        PublishedOgImageFileId = OgImageFileId;
        PublishedCanonicalUrl = CanonicalUrl;
        PublishedNoIndex = NoIndex;
        PublishedHash = Check.Length(hash, nameof(hash), CMSConsts.MaxHashLength);
        PublishedAt = now;
        IsPublished = true;
        ReviewStatus = PageReviewStatus.None;
        ReviewNote = null;
    }

    /// <summary>
    /// Copies the title and SEO fields onto the published snapshot. Published HTML is left as stored.
    /// </summary>
    public virtual void PublishMetadata()
    {
        PublishedTitle = Title;
        PublishedMetaTitle = MetaTitle;
        PublishedMetaDescription = MetaDescription;
        PublishedCanonicalUrl = CanonicalUrl;
        PublishedNoIndex = NoIndex;
    }

    /// <summary>
    /// Fills a blog-index title and description when the stored copy is still the generic label or empty.
    /// A title or description an editor already set is left as stored. A published language updates its live snapshot.
    /// </summary>
    public virtual bool ApplyBlogIndexDefaults(string title, string description)
    {
        var changed = false;
        if (CmsBlogIndex.UseDefaultTitle(Title, MetaTitle) && !string.IsNullOrWhiteSpace(title))
        {
            SetTitle(title);
            changed = true;
        }

        var nextMetaTitle = string.IsNullOrWhiteSpace(MetaTitle) || CmsBlogIndex.IsGenericTitle(MetaTitle)
            ? Title
            : MetaTitle;
        if (string.IsNullOrWhiteSpace(MetaDescription) && !string.IsNullOrWhiteSpace(description))
        {
            SetSeo(nextMetaTitle, description, OgImageFileId, CanonicalUrl, NoIndex);
            changed = true;
        }
        else if (changed)
        {
            SetSeo(nextMetaTitle, MetaDescription, OgImageFileId, CanonicalUrl, NoIndex);
        }

        if (changed && IsPublished)
        {
            PublishMetadata();
        }

        return changed;
    }

    /// <summary>
    /// Copies the shared draft stylesheet and script onto an already published language
    /// without publishing its HTML.
    /// </summary>
    public virtual bool CopyDraftAssetsToPublished(string hash)
    {
        if (!IsPublished
            || (string.Equals(Normalize(DraftCss), Normalize(PublishedCss), StringComparison.Ordinal)
                && string.Equals(Normalize(DraftJs), Normalize(PublishedJs), StringComparison.Ordinal)))
        {
            return false;
        }

        PublishedCss = DraftCss;
        PublishedJs = DraftJs;
        PublishedHash = Check.Length(hash, nameof(hash), CMSConsts.MaxHashLength);
        return true;
    }

    public virtual void Unpublish() => IsPublished = false;

    public virtual void RequestReview(string? note)
    {
        ReviewStatus = PageReviewStatus.InReview;
        ReviewNote = Check.Length(note?.Trim(), nameof(note), CMSConsts.MaxReviewNoteLength);
    }

    public virtual void Approve(string? note)
    {
        ReviewStatus = PageReviewStatus.Approved;
        ReviewNote = Check.Length(note?.Trim(), nameof(note), CMSConsts.MaxReviewNoteLength);
    }

    public virtual void RequestChanges(string note)
    {
        var reviewNote = Check.Length(Check.NotNullOrWhiteSpace(note, nameof(note)).Trim(), nameof(note), CMSConsts.MaxReviewNoteLength);
        ReviewStatus = PageReviewStatus.ChangesRequested;
        ReviewNote = reviewNote;
    }

    public virtual void MarkTranslatedFrom(string sourceCulture, string sourceHash)
    {
        SourceCulture = Check.NotNullOrWhiteSpace(sourceCulture, nameof(sourceCulture), CMSConsts.MaxCultureLength);
        SourceHashAtTranslation = Check.Length(sourceHash, nameof(sourceHash), CMSConsts.MaxHashLength);
    }

    private static string Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value!.Trim();
}
