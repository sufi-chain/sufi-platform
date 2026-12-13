using System;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>Compares the page-settings sheet with the values loaded when it opened.</summary>
public static class CmsPageMetaDirty
{
    public static bool IsDirty(
        string? title,
        string? excerpt,
        Guid? coverImageFileId,
        string? slug,
        string? metaTitle,
        string? metaDescription,
        string? canonicalUrl,
        bool noIndex,
        string? loadedTitle,
        string? loadedExcerpt,
        Guid? loadedCoverImageFileId,
        string? loadedSlug,
        string? loadedMetaTitle,
        string? loadedMetaDescription,
        string? loadedCanonicalUrl,
        bool loadedNoIndex,
        bool showBreadcrumb = false,
        bool loadedShowBreadcrumb = false) =>
        !Same(title, loadedTitle)
        || !Same(excerpt, loadedExcerpt)
        || coverImageFileId != loadedCoverImageFileId
        || !Same(slug, loadedSlug)
        || !Same(metaTitle, loadedMetaTitle)
        || !Same(metaDescription, loadedMetaDescription)
        || !Same(canonicalUrl, loadedCanonicalUrl)
        || noIndex != loadedNoIndex
        || showBreadcrumb != loadedShowBreadcrumb;

    private static bool Same(string? left, string? right) =>
        string.Equals(left ?? string.Empty, right ?? string.Empty, StringComparison.Ordinal);
}
