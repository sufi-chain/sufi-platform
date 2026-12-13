using System;
using System.Collections.Generic;
using System.Linq;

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
