using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// The public blog index (<c>/blog</c> and <c>/{culture}/blog</c>). The unprefixed URL is the site default culture.
/// </summary>
public static class CmsBlogIndex
{
    public static bool IsPage(PageKind kind, string? slug) =>
        kind == PageKind.Page && string.Equals(slug, CMSConsts.BlogSlug, StringComparison.OrdinalIgnoreCase);

    /// <summary>Titles that are still the built-in label, not an editor-written blog-index title.</summary>
    public static bool IsGenericTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return true;
        }

        var value = title.Trim();
        return value.Equals("Blog", StringComparison.OrdinalIgnoreCase)
            || value.Equals("وبلاگ", StringComparison.Ordinal)
            || value.Equals("المدونة", StringComparison.Ordinal)
            || value.Equals("Public:Blog:Title", StringComparison.Ordinal)
            || value.Equals("Public:Blog:MetaTitle", StringComparison.Ordinal)
            || value.Equals("Seed:Page:Blog", StringComparison.Ordinal)
            || value.Equals("Blog.Archive", StringComparison.Ordinal)
            || value.Equals("Blog.ArchiveTitle", StringComparison.Ordinal);
    }

    /// <summary>Use the localized blog-index title when no meta title has been saved over the generic label.</summary>
    public static bool UseDefaultTitle(string? title, string? metaTitle) =>
        string.IsNullOrWhiteSpace(metaTitle) && IsGenericTitle(title);

    public static IReadOnlyList<(string Culture, string Location)> Locations(string? defaultCulture, IEnumerable<string>? cultures)
    {
        var fallback = string.IsNullOrWhiteSpace(defaultCulture) ? "en" : defaultCulture.Trim();
        var names = (cultures ?? Array.Empty<string>())
            .Where(culture => !string.IsNullOrWhiteSpace(culture))
            .Select(culture => culture.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (names.Count == 0)
        {
            names.Add(fallback);
        }
        else if (!names.Any(culture => string.Equals(culture, fallback, StringComparison.OrdinalIgnoreCase)))
        {
            names.Insert(0, fallback);
        }

        return names
            .Select(culture => (culture, CmsUrls.Localize(CmsUrls.BlogPath, culture, fallback)))
            .ToList();
    }
}
