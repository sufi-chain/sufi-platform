using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Decides when a published public menu is still the landing-page anchor list and the header should show
/// Home, About, Contact, and Blog instead.
/// </summary>
public static class CmsPublicMenuLinks
{
    public static bool IsInPageAnchor(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var hash = url.IndexOf('#');
        if (hash < 0)
        {
            return false;
        }

        return IsHomePath(url[..hash]);
    }

    /// <summary>
    /// True when the menu is empty, or it is only the home link plus in-page anchors.
    /// A menu that already links to another page is left in place.
    /// </summary>
    public static readonly string[] OptionalPageSlugs = ["about", "contact"];

    /// <summary>
    /// About and Contact are optional starter pages. A header or footer link to one of them
    /// is kept only when that page is published.
    /// </summary>
    public static string? OptionalPageSlug(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var path = url.Trim();
        var query = path.IndexOfAny(['?', '#']);
        if (query >= 0)
        {
            path = path[..query];
        }

        var stripped = CmsUrls.StripCulturePrefixes(path).Trim('/');
        if (!stripped.StartsWith("p/", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var slug = stripped[2..];
        return OptionalPageSlugs.FirstOrDefault(item => string.Equals(item, slug, StringComparison.OrdinalIgnoreCase));
    }

    public static string OmitUnpublishedPageLinks(string? html, IEnumerable<string> publishedSlugs)
    {
        var source = html ?? string.Empty;
        var published = new HashSet<string>(publishedSlugs, StringComparer.OrdinalIgnoreCase);
        return Regex.Replace(
            source,
            @"<li\b[^>]*>\s*<a\b[^>]*\bhref\s*=\s*[""']([^""']+)[""'][^>]*>.*?</a>\s*</li>",
            match =>
            {
                var slug = OptionalPageSlug(match.Groups[1].Value);
                return slug != null && !published.Contains(slug) ? string.Empty : match.Value;
            },
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
    }

    public static bool NeedsStarterLinks(IEnumerable<string?> urls)
    {
        var list = urls.Where(url => !string.IsNullOrWhiteSpace(url)).ToList();
        if (list.Count == 0)
        {
            return true;
        }

        var hasAnchor = list.Any(IsInPageAnchor);
        var hasPage = list.Any(url => !IsInPageAnchor(url) && !IsHomePath(url));
        return hasAnchor && !hasPage;
    }

    private static bool IsHomePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var cut = path.IndexOf('?');
        if (cut >= 0)
        {
            path = path[..cut];
        }

        var stripped = CmsUrls.StripCulturePrefixes(path);
        return stripped.Length == 0 || stripped == "/";
    }
}
