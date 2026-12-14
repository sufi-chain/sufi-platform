using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Site;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

public static class CmsPageMapper
{
    public static PageDto ToDto(Page page)
    {
        return new PageDto
        {
            Id = page.Id,
            TenantId = page.TenantId,
            Kind = page.Kind,
            Slug = page.Slug,
            Status = page.Status,
            PublishedAt = page.PublishedAt,
            ScheduledAt = page.ScheduledAt,
            ExpiresAt = page.ExpiresAt,
            AuthorUserId = page.AuthorUserId,
            DefaultCulture = page.DefaultCulture,
            TemplateId = page.TemplateId,
            IsSectionTemplate = page.IsSectionTemplate,
            ShowInNavigation = page.ShowInNavigation,
            NavigationOrder = page.NavigationOrder,
            ShowBreadcrumb = page.ShowBreadcrumb,
            EditLockUserId = page.EditLockUserId,
            EditLockExpiresAt = page.EditLockExpiresAt,
            CreationTime = page.CreationTime,
            CreatorId = page.CreatorId,
            LastModificationTime = page.LastModificationTime,
            LastModifierId = page.LastModifierId,
            Variants = page.Variants
                .OrderByDescending(v => string.Equals(v.Culture, page.DefaultCulture, StringComparison.OrdinalIgnoreCase))
                .ThenBy(v => v.Culture)
                .Select(v => ToVariantDto(page, v))
                .ToList()
        };
    }

    public static PageVariantDto ToVariantDto(Page page, PageVariant variant)
    {
        var source = variant.SourceCulture == null ? null : page.FindVariant(variant.SourceCulture);
        return new PageVariantDto
        {
            Id = variant.Id,
            Culture = variant.Culture,
            IsRightToLeft = SiteSettings.IsRightToLeft(variant.Culture),
            Title = variant.Title,
            Excerpt = variant.Excerpt,
            CoverImageFileId = variant.CoverImageFileId,
            DraftHtml = variant.DraftHtml,
            DraftCss = variant.DraftCss,
            DraftJs = variant.DraftJs,
            DraftUpdatedAt = variant.DraftUpdatedAt,
            PublishedHtml = variant.PublishedHtml,
            PublishedCss = variant.PublishedCss,
            PublishedJs = variant.PublishedJs,
            PublishedHash = variant.PublishedHash,
            PublishedAt = variant.PublishedAt,
            IsPublished = variant.IsPublished,
            HasUnpublishedChanges = variant.HasUnpublishedChanges(),
            MetaTitle = variant.MetaTitle,
            MetaDescription = variant.MetaDescription,
            OgImageFileId = variant.OgImageFileId,
            CanonicalUrl = variant.CanonicalUrl,
            NoIndex = variant.NoIndex,
            ReviewStatus = variant.ReviewStatus,
            ReviewNote = variant.ReviewNote,
            SourceCulture = variant.SourceCulture,
            SourceChangedSinceTranslation = source != null
                && variant.SourceHashAtTranslation != null
                && !string.Equals(DraftHash(source), variant.SourceHashAtTranslation, StringComparison.Ordinal)
        };
    }

    public static PageListItemDto ToListItem(Page page, string? lockUserName = null)
    {
        var variant = page.Variants.Count == 0 ? null : page.GetDefaultVariant();
        return new PageListItemDto
        {
            Id = page.Id,
            Kind = page.Kind,
            Slug = page.Slug,
            Status = page.Status,
            Title = variant?.Title ?? page.Slug,
            Cultures = page.Variants.Select(v => v.Culture).OrderBy(c => c).ToList(),
            ReviewStatus = page.Variants.Select(v => v.ReviewStatus).DefaultIfEmpty(PageReviewStatus.None).Max(),
            HasUnpublishedChanges = page.Variants.Any(v => v.HasUnpublishedChanges()),
            PublishedAt = page.PublishedAt,
            ScheduledAt = page.ScheduledAt,
            ExpiresAt = page.ExpiresAt,
            IsSectionTemplate = page.IsSectionTemplate,
            ShowInNavigation = page.ShowInNavigation,
            EditLockUserId = page.EditLockUserId,
            EditLockUserName = lockUserName,
            EditLockExpiresAt = page.EditLockExpiresAt,
            LastModificationTime = page.LastModificationTime ?? page.CreationTime
        };
    }

    public static PageListItemDto ToListItem(PageListSummary page, string? lockUserName = null)
    {
        return new PageListItemDto
        {
            Id = page.Id,
            Kind = page.Kind,
            Slug = page.Slug,
            Status = page.Status,
            Title = string.IsNullOrWhiteSpace(page.Title) ? page.Slug : page.Title,
            Cultures = page.Variants.Select(variant => variant.Culture).OrderBy(culture => culture).ToList(),
            ReviewStatus = page.Variants.Select(variant => variant.ReviewStatus).DefaultIfEmpty(PageReviewStatus.None).Max(),
            HasUnpublishedChanges = page.HasUnpublishedChanges,
            PublishedAt = page.PublishedAt,
            ScheduledAt = page.ScheduledAt,
            ExpiresAt = page.ExpiresAt,
            IsSectionTemplate = page.IsSectionTemplate,
            ShowInNavigation = page.ShowInNavigation,
            EditLockUserId = page.EditLockUserId,
            EditLockUserName = lockUserName,
            EditLockExpiresAt = page.EditLockExpiresAt,
            LastModificationTime = page.LastModificationTime
        };
    }

    public static string DraftHash(PageVariant variant) => CmsHtml.Hash(variant.DraftHtml, variant.DraftCss, variant.DraftJs);

    public static CmsStyleGuardIssueDto ToDto(CmsStyleGuardIssue issue) => new()
    {
        Code = issue.Code,
        Detail = issue.Detail,
        IsBlocking = issue.IsBlocking
    };
}
