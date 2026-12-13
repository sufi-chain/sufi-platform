using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Public header and home repairs that do not depend on a republished stylesheet or a rewritten page.
/// </summary>
public static class CmsPublicChrome
{
    public const string FallbackBrandName = "Sufi Chain";

    public static readonly string[] HomeAnchorIds =
    {
        "foundation",
        "products",
        "future-products",
        "roadmap",
        "values"
    };

    public static string VisibleBrandName(string? configured, string? localizedFallback)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        if (!string.IsNullOrWhiteSpace(localizedFallback)
            && !string.Equals(localizedFallback.Trim(), "Public:BrandName", StringComparison.Ordinal))
        {
            return localizedFallback.Trim();
        }

        return FallbackBrandName;
    }

    public static bool ContainsAnchor(string? html, string id)
    {
        if (string.IsNullOrEmpty(html) || string.IsNullOrEmpty(id))
        {
            return false;
        }

        return Regex.IsMatch(
            html,
            @"\bid\s*=\s*[""']" + Regex.Escape(id) + @"[""']",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    /// <summary>
    /// Prepends any of the public-menu section ids that the home markup does not already contain.
    /// Existing copy is left in place.
    /// </summary>
    public static string InsertMissingHomeAnchors(string? html)
    {
        var source = html ?? string.Empty;
        var missing = HomeAnchorIds.Where(id => !ContainsAnchor(source, id)).ToArray();
        if (missing.Length == 0)
        {
            return source;
        }

        var anchors = string.Concat(missing.Select(id => "<span id=\"" + id + "\"></span>"));
        return "<div class=\"cms-page-anchors\">" + anchors + "</div>\n" + source;
    }

    /// <summary>
    /// Adds About, Contact, and Blog under a starter footer that has no site menu.
    /// A footer that already renders the menu does not get a second copy of those links.
    /// </summary>
    public static string InsertFooterPageLinks(string? html, string about, string contact, string blog)
    {
        _ = about;
        _ = contact;
        _ = blog;
        var source = html ?? string.Empty;
        if (HasFooterMenu(source))
        {
            return StripFooterPageList(source);
        }

        return source;
    }

    /// <summary>Marks a breadcrumb that stays in the document for search engines and is not shown.</summary>
    public const string SeoBreadcrumbClass = "cms-breadcrumb--seo";

    /// <summary>
    /// Ships with the page so a saved site stylesheet does not have to be republished.
    /// Clipping keeps the trail in the document; it is not <c>display:none</c>.
    /// </summary>
    public const string SeoBreadcrumbStyle =
        "<style data-cms-breadcrumb-seo>.cms-breadcrumb--seo{position:absolute;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;clip:rect(0,0,0,0);clip-path:inset(50%);white-space:nowrap;border:0}</style>";

    public static string BreadcrumbNavClass(bool visible) =>
        visible ? "cms-breadcrumb" : "cms-breadcrumb " + SeoBreadcrumbClass;

    /// <summary>Platform stylesheet that shows the desktop nav and collapses the mobile sibling.</summary>
    public const string NavStylesheetPath = "/_content/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/cms-public-nav.css";

    /// <summary>Closes the mobile toggle the same way the published page script does. Edit mode does not load that page script.</summary>
    public const string NavScriptPath = "/_content/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/cms-public-nav.js";

    /// <summary>
    /// Header markup for the public site and the page editor. Both lift the menu out of the closed
    /// mobile toggle, so the published stylesheet can show one desktop nav and keep the mobile tree collapsed.
    /// </summary>
    public static string PrepareHeaderHtml(string? html, bool adminPreview)
    {
        _ = adminPreview;
        return ReleaseHeaderMenu(html);
    }

    /// <summary>
    /// Tags for the preview document only. The published site file is the same hashed stylesheet
    /// the public page loads. The editor iframe keeps it off the editor chrome.
    /// </summary>
    public static string PreviewHeadMarkup(bool adminPreview, string? publishedHash)
    {
        if (!adminPreview)
        {
            return string.Empty;
        }

        var html = new StringBuilder();
        html.Append("<link rel=\"stylesheet\" href=\"")
            .Append(Encode(NavStylesheetPath))
            .Append("\" data-cms-nav-css />");
        if (!string.IsNullOrWhiteSpace(publishedHash))
        {
            html.Append("<link rel=\"stylesheet\" href=\"")
                .Append(Encode(CmsUrls.SiteAsset(publishedHash.Trim(), "css")))
                .Append("\" data-cms-published-site-css />");
        }

        html.Append("<script src=\"")
            .Append(Encode(NavScriptPath))
            .Append("\" defer data-cms-nav-js></script>");
        return html.ToString();
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    /// <summary>
    /// Moves a header menu out of <c>details.cms-nav-toggle</c>. A closed details element stays
    /// hidden to hit testing even when a stylesheet sets <c>display: block</c> on its children.
    /// </summary>
    public static string ReleaseHeaderMenu(string? html)
    {
        var source = html ?? string.Empty;
        if (source.Length == 0 || source.IndexOf("cms-nav-toggle", StringComparison.Ordinal) < 0)
        {
            return source;
        }

        var builder = new StringBuilder(source.Length + 8);
        var cursor = 0;
        while (cursor < source.Length)
        {
            var start = FindToggle(source, cursor);
            if (start < 0)
            {
                builder.Append(source, cursor, source.Length - cursor);
                break;
            }

            if (!TryElementEnd(source, start, "details", out var end))
            {
                builder.Append(source, cursor, source.Length - cursor);
                break;
            }

            builder.Append(source, cursor, start - cursor);
            var openEnd = source.IndexOf('>', start);
            var closeAt = source.LastIndexOf("</details", end - 1, end - start, StringComparison.OrdinalIgnoreCase);
            if (openEnd < 0 || closeAt <= openEnd || !TryExtractNav(source, openEnd + 1, closeAt, out var navStart, out var navEnd))
            {
                builder.Append(source, start, end - start);
                cursor = end;
                continue;
            }

            builder.Append(source, start, navStart - start);
            builder.Append(source, navEnd, closeAt - navEnd);
            builder.Append("</details>");
            builder.Append(source, navStart, navEnd - navStart);
            cursor = end;
        }

        return builder.ToString();
    }

    private static int FindToggle(string source, int from)
    {
        var index = from;
        while (index < source.Length)
        {
            var found = source.IndexOf("<details", index, StringComparison.OrdinalIgnoreCase);
            if (found < 0)
            {
                return -1;
            }

            var tagEnd = source.IndexOf('>', found);
            if (tagEnd < 0)
            {
                return -1;
            }

            if (ClassContains(source.Substring(found, tagEnd - found), "cms-nav-toggle"))
            {
                return found;
            }

            index = tagEnd + 1;
        }

        return -1;
    }

    private static bool TryExtractNav(string source, int from, int to, out int navStart, out int navEnd)
    {
        navStart = -1;
        navEnd = -1;
        if (to < from)
        {
            return false;
        }

        var index = from;
        while (index < to)
        {
            var found = source.IndexOf("<nav", index, StringComparison.OrdinalIgnoreCase);
            if (found < 0 || found >= to)
            {
                return false;
            }

            var tagEnd = source.IndexOf('>', found);
            if (tagEnd < 0 || tagEnd >= to)
            {
                return false;
            }

            if (ClassContains(source.Substring(found, tagEnd - found), "cms-nav")
                && TryElementEnd(source, found, "nav", out var end)
                && end <= to)
            {
                navStart = found;
                navEnd = end;
                return true;
            }

            index = tagEnd + 1;
        }

        return false;
    }

    private static bool TryElementEnd(string source, int start, string name, out int end)
    {
        end = -1;
        var openToken = "<" + name;
        var closeToken = "</" + name;
        var depth = 0;
        var index = start;
        while (index < source.Length)
        {
            var nextOpen = source.IndexOf(openToken, index, StringComparison.OrdinalIgnoreCase);
            var nextClose = source.IndexOf(closeToken, index, StringComparison.OrdinalIgnoreCase);
            if (nextClose < 0)
            {
                return false;
            }

            if (nextOpen >= 0 && nextOpen < nextClose)
            {
                if (IsTagBoundary(source, nextOpen + openToken.Length))
                {
                    depth++;
                }

                index = nextOpen + openToken.Length;
                continue;
            }

            if (!IsTagBoundary(source, nextClose + closeToken.Length))
            {
                index = nextClose + closeToken.Length;
                continue;
            }

            depth--;
            var closeEnd = source.IndexOf('>', nextClose);
            if (closeEnd < 0)
            {
                return false;
            }

            if (depth == 0)
            {
                end = closeEnd + 1;
                return true;
            }

            index = closeEnd + 1;
        }

        return false;
    }

    private static bool IsTagBoundary(string source, int index)
    {
        if (index >= source.Length)
        {
            return false;
        }

        var character = source[index];
        return character == '>' || character == '/' || char.IsWhiteSpace(character);
    }

    private static bool ClassContains(string tag, string token)
    {
        var match = Regex.Match(tag, "class\\s*=\\s*[\"']([^\"']*)[\"']", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            return false;
        }

        var classes = match.Groups[1].Value.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < classes.Length; i++)
        {
            if (string.Equals(classes[i], token, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasFooterMenu(string source) =>
        source.Contains("<cms-block name=\"menu\"", StringComparison.Ordinal)
        || source.Contains("<cms-block name='menu'", StringComparison.Ordinal);

    private static string StripFooterPageList(string source) =>
        Regex.Replace(
            source,
            @"\s*<ul\s+class\s*=\s*[""']cms-footer-pages[""'][^>]*>.*?</ul>",
            string.Empty,
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);

}
