using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCMS;

public enum CmsRouteKind
{
    Home,
    Page,
    BlogIndex,
    Post,
    Category,
    Search,
    Share,
    Preview,

    /// <summary>A built-in culture prefix whose remainder is not a public CMS route, such as <c>/en/qa-no-such-page</c>.</summary>
    NotFound
}

public sealed class CmsRoute
{
    public CmsRoute(CmsRouteKind kind, string? culture, string? slug)
    {
        Kind = kind;
        Culture = culture;
        Slug = slug;
    }

    public CmsRouteKind Kind { get; }

    /// <summary>The URL culture prefix, or <c>null</c> for the unprefixed default culture.</summary>
    public string? Culture { get; }

    /// <summary>Page or post slug, share token, or preview page id.</summary>
    public string? Slug { get; }

    /// <summary>Draft routes are never cached and never indexed.</summary>
    public bool IsDraft => Kind is CmsRouteKind.Share or CmsRouteKind.Preview;
}

/// <summary>
/// Classifies host URLs owned by the CMS public site. The default culture has no prefix; other cultures use
/// <c>/{culture}/...</c>. Whether a prefix is an enabled culture is checked against the site, not here.
/// </summary>
public static class CMSRouteMatcher
{
    public const string SharePrefix = "/cms/share";
    public const string PreviewPrefix = "/cms/preview";
    public const string PanelPreviewPrefix = "/panel/cms/preview";

    private static readonly string[] ExcludedPrefixes =
    {
        "/panel",
        "/kb",
        "/account",
        "/api",
        "/swagger",
        "/support",
        "/cms",
        "/_content",
        "/_framework",
        "/_blazor"
    };

    private static readonly Regex CultureSegment = new(
        "^[a-z]{2,3}(-[A-Za-z0-9]{2,8})*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool IsCMSPublicRoute(string? path) => TryMatch(path, out _);

    public static bool IsCultureSegment(string? segment) =>
        !string.IsNullOrEmpty(segment) && CultureSegment.IsMatch(segment) && !IsReservedFirstSegment(segment!);

    public static bool TryMatch(string? path, out CmsRoute route)
    {
        route = new CmsRoute(CmsRouteKind.Home, null, null);
        var normalized = Normalize(path);

        if (IsZone(normalized, SharePrefix))
        {
            route = new CmsRoute(CmsRouteKind.Share, null, Segment(normalized, 2));
            return route.Slug != null;
        }

        if (IsZone(normalized, PreviewPrefix))
        {
            route = new CmsRoute(CmsRouteKind.Preview, null, Segment(normalized, 2));
            return route.Slug != null && Guid.TryParse(route.Slug, out _);
        }

        // PanelHost editor iframe: /panel/cms/preview/{pageId} (same draft preview, panel zone path).
        if (IsZone(normalized, PanelPreviewPrefix))
        {
            route = new CmsRoute(CmsRouteKind.Preview, null, Segment(normalized, 3));
            return route.Slug != null && Guid.TryParse(route.Slug, out _);
        }

        if (ExcludedPrefixes.Any(prefix => IsZone(normalized, prefix)))
        {
            return false;
        }

        var segments = normalized.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        string? culture = null;
        if (segments.Length > 0 && IsCultureSegment(segments[0]))
        {
            culture = segments[0];
            segments = segments.Skip(1).ToArray();

            // Culture-prefixed knowledge base and public form routes belong to those modules.
            if (segments.Length > 0 && (Is(segments[0], "kb") || Is(segments[0], "forms")))
            {
                return false;
            }
        }

        switch (segments.Length)
        {
            case 0:
                route = new CmsRoute(CmsRouteKind.Home, culture, null);
                return true;
            case 1 when Is(segments[0], "blog"):
                route = new CmsRoute(CmsRouteKind.BlogIndex, culture, null);
                return true;
            case 1 when Is(segments[0], "search"):
                route = new CmsRoute(CmsRouteKind.Search, culture, null);
                return true;
            case 1 when Is(segments[0], "contact"):
                route = new CmsRoute(CmsRouteKind.Page, culture, "contact");
                return true;
            case 2 when Is(segments[0], "p"):
                route = new CmsRoute(CmsRouteKind.Page, culture, segments[1]);
                return true;
            case 2 when Is(segments[0], "blog") && !Is(segments[1], "rss.xml"):
                route = new CmsRoute(CmsRouteKind.Post, culture, segments[1]);
                return true;
            case 2 when Is(segments[0], "category"):
                route = new CmsRoute(CmsRouteKind.Category, culture, segments[1]);
                return true;
            default:
                if (culture != null
                    && CmsRouteCulture.BuiltInCultures.Any(item => Is(item, culture)))
                {
                    route = new CmsRoute(CmsRouteKind.NotFound, culture, null);
                    return true;
                }

                return false;
        }
    }

    private static bool Is(string value, string expected) => string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    private static bool IsReservedFirstSegment(string segment) =>
        Is(segment, "p") || Is(segment, "blog") || Is(segment, "category") || Is(segment, "cms");

    private static string? Segment(string path, int index)
    {
        var segments = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        return segments.Length > index ? segments[index] : null;
    }

    private static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var value = path!;
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute) && !value.StartsWith("/", StringComparison.Ordinal))
        {
            value = absolute.AbsolutePath;
        }

        var query = value.IndexOfAny(new[] { '?', '#' });
        if (query >= 0)
        {
            value = value.Substring(0, query);
        }

        return value.StartsWith("/", StringComparison.Ordinal) ? value : "/" + value;
    }

    private static bool IsZone(string path, string zonePrefix) =>
        path.Equals(zonePrefix, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(zonePrefix + "/", StringComparison.OrdinalIgnoreCase);
}
