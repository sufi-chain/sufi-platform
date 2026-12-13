using System;
using System.Linq;
using System.Text;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Public URL conventions. The default culture is unprefixed; other cultures use <c>/{culture}</c>.
/// </summary>
public static class CmsUrls
{
    public const string PagePrefix = "/p/";
    public const string BlogPath = "/blog";
    public const string CategoryPath = "/category";
    public const string SearchPath = "/search";
    public const string PreviewSharePath = "/cms/share/";
    public const string PreviewPath = "/cms/preview/";
    public const string PanelPreviewPath = "/panel/cms/preview/";

    /// <summary>
    /// Authenticated draft preview; <paramref name="edit"/> loads the inline-edit bridge.
    /// PanelHost (and any /panel editor) uses <see cref="PanelPreviewPath"/> so the iframe stays same-origin.
    /// </summary>
    public static string Preview(Guid pageId, string? culture, bool edit, bool panelHost = false)
    {
        var url = (panelHost ? PanelPreviewPath : PreviewPath) + pageId.ToString("D");
        var query = string.IsNullOrWhiteSpace(culture) ? string.Empty : "culture=" + Uri.EscapeDataString(culture!);
        if (edit)
        {
            query += (query.Length == 0 ? string.Empty : "&") + "edit=1";
        }

        return query.Length == 0 ? url : url + "?" + query;
    }

    /// <summary>True when the editor (or current request) lives under the panel zone.</summary>
    public static bool IsPanelContext(string? pathOrUri)
    {
        if (string.IsNullOrWhiteSpace(pathOrUri))
        {
            return false;
        }

        var path = pathOrUri!;
        if (Uri.TryCreate(path, UriKind.Absolute, out var absolute))
        {
            path = absolute.AbsolutePath;
        }

        var query = path.IndexOfAny(['?', '#']);
        if (query >= 0)
        {
            path = path[..query];
        }

        return path.Equals("/panel", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/panel/", StringComparison.OrdinalIgnoreCase);
    }

    public static string Page(PageKind kind, string slug, string culture, string defaultCulture)
    {
        var path = kind switch
        {
            PageKind.Post => BlogPath + "/" + slug,
            PageKind.Page when string.Equals(slug, CMSConsts.HomeSlug, StringComparison.OrdinalIgnoreCase) => "/",
            PageKind.Page when string.Equals(slug, CMSConsts.BlogSlug, StringComparison.OrdinalIgnoreCase) => BlogPath,
            _ => PagePrefix + slug
        };

        return Localize(path, culture, defaultCulture);
    }

    public static string Localize(string path, string? culture, string defaultCulture)
    {
        if (string.IsNullOrWhiteSpace(culture) || string.Equals(culture, defaultCulture, StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        var prefix = "/" + culture!.ToLowerInvariant();
        return path == "/" ? prefix : prefix + path;
    }

    /// <summary>
    /// Removes one or more leading built-in culture prefixes (<c>/fa</c>, <c>/en</c>, <c>/ar</c>, <c>/es</c>).
    /// <c>/fa/blog</c> and a stacked <c>/en/fa/blog</c> both become <c>/blog</c>.
    /// </summary>
    public static string StripCulturePrefixes(string? path)
    {
        var current = string.IsNullOrWhiteSpace(path) ? "/" : path.Trim();
        if (current.Contains("://", StringComparison.Ordinal))
        {
            return current;
        }

        if (!current.StartsWith('/'))
        {
            current = "/" + current;
        }

        while (true)
        {
            var stripped = false;
            foreach (var known in CmsRouteCulture.BuiltInCultures)
            {
                var prefix = "/" + known;
                if (current.Equals(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return "/";
                }

                if (!current.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                current = current[prefix.Length..];
                if (current.Length == 0)
                {
                    current = "/";
                }

                stripped = true;
                break;
            }

            if (!stripped)
            {
                return current;
            }
        }
    }

    /// <summary>
    /// A language-switcher target: the same page, explicitly in <paramref name="culture"/>. Any culture prefix already
    /// on <paramref name="url"/> is removed first, so a switch from <c>/fa/blog</c> to English is <c>/en/blog</c>
    /// and not <c>/en/fa/blog</c>. The default culture is prefixed too (for example <c>/en</c>). Its canonical stays
    /// the unprefixed URL, which serves the site default culture for every visitor (sufi-chain#943).
    /// <paramref name="defaultCulture"/> stays in the signature for that contract.
    /// </summary>
    public static string SwitchLink(string url, string? culture, string defaultCulture)
    {
        _ = defaultCulture;
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(culture))
        {
            return url ?? string.Empty;
        }

        if (url.Contains("://", StringComparison.Ordinal))
        {
            return url;
        }

        var suffix = string.Empty;
        var path = url;
        var cut = path.IndexOfAny(['?', '#']);
        if (cut >= 0)
        {
            suffix = path[cut..];
            path = path[..cut];
        }

        path = StripCulturePrefixes(path);
        var prefix = "/" + culture.Trim().ToLowerInvariant();
        if (path.Length == 0 || path == "/")
        {
            return prefix + suffix;
        }

        if (!path.StartsWith('/'))
        {
            path = "/" + path;
        }

        return prefix + path + suffix;
    }

    public static string Media(Guid fileId, string? fileName = null)
    {
        var name = SlugifyFileName(fileName);
        return CMSConsts.MediaUrlPrefix + fileId.ToString("D") + (name.Length == 0 ? string.Empty : "/" + name);
    }

    /// <summary>
    /// Absolute public media URL on <paramref name="baseUri"/>'s host.
    /// A root-relative path is used, so a panel path on that host does not stay in the result.
    /// </summary>
    public static string AbsoluteMedia(string? baseUri, Guid fileId, string? fileName = null)
    {
        var relative = Media(fileId, fileName);
        if (string.IsNullOrWhiteSpace(baseUri) || !Uri.TryCreate(baseUri, UriKind.Absolute, out var origin))
        {
            return relative;
        }

        return new Uri(origin, relative).AbsoluteUri;
    }

    public static string SiteAsset(string hash, string extension) => CMSConsts.AssetUrlPrefix + "site/" + hash + "." + extension;

    public static string PageAsset(Guid variantId, string hash, string extension) =>
        CMSConsts.AssetUrlPrefix + "page/" + variantId.ToString("N") + "/" + hash + "." + extension;

    private static string SlugifyFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(fileName!.Length);
        foreach (var c in fileName.Trim().ToLowerInvariant())
        {
            builder.Append(char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_' ? c : '-');
        }

        return string.Join("-", builder.ToString().Split(new[] { '-' }, StringSplitOptions.RemoveEmptyEntries).Take(12));
    }
}
