using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>
/// One 301 from a console public URL to the same path on the public origin.
/// A renamed path resolves to its final public path in that same response, so the browser does not chain hops.
/// Targets outside the configured public origin are not followed.
/// </summary>
public static class CmsPublicCutover
{
    public static bool TryGetSite(CmsPublicCutoverOptions? options, string? host, out CmsPublicCutoverSite site)
    {
        site = new CmsPublicCutoverSite();
        if (options is not { Enabled: true })
        {
            return false;
        }

        return TryMatchSite(options, host, out site);
    }

    /// <summary>
    /// Matches <paramref name="host"/> to a configured console site. Does not read <see cref="CmsPublicCutoverOptions.Enabled"/>.
    /// The cutover middleware is the switch. A later provider can ignore this list.
    /// </summary>
    public static bool TryMatchSite(CmsPublicCutoverOptions? options, string? host, out CmsPublicCutoverSite site)
    {
        site = new CmsPublicCutoverSite();
        if (options == null)
        {
            return false;
        }

        var needle = HostOnly(host);
        if (needle.Length == 0)
        {
            return false;
        }

        foreach (var candidate in options.Sites)
        {
            if (string.Equals(HostOnly(candidate.ConsoleHost), needle, StringComparison.OrdinalIgnoreCase)
                && Origin(candidate.PublicOrigin) != null)
            {
                site = candidate;
                return true;
            }
        }

        return false;
    }

    /// <summary>Scheme and authority of a configured public origin, or null when the value is not an http(s) URL.</summary>
    public static string? NormalizeOrigin(string? value) => Origin(value);

    public static bool TryRedirect(
        CmsPublicCutoverOptions? options,
        string? host,
        string? path,
        string? query,
        IReadOnlyDictionary<string, string>? rules,
        out string location)
    {
        location = "";
        if (!TryGetSite(options, host, out var site))
        {
            return false;
        }

        return TryRedirectToOrigin(options, site.PublicOrigin, path, query, rules, out location);
    }

    /// <summary>
    /// One 301 onto <paramref name="publicOrigin"/>. The origin comes from <see cref="ICmsPublicOriginProvider"/>.
    /// Stays off while <see cref="CmsPublicCutoverOptions.Enabled"/> is false. A renamed path is the final URL in this response.
    /// </summary>
    public static bool TryRedirectToOrigin(
        CmsPublicCutoverOptions? options,
        string? publicOrigin,
        string? path,
        string? query,
        IReadOnlyDictionary<string, string>? rules,
        out string location)
    {
        location = "";
        if (options is not { Enabled: true })
        {
            return false;
        }

        var origin = Origin(publicOrigin);
        if (origin == null)
        {
            return false;
        }

        var start = Normalize(path);
        if (IsExcluded(start))
        {
            return false;
        }

        var final = Follow(start, options!.RenamedPaths, rules, origin);
        if (IsExcluded(final) || !IsPublicPath(final))
        {
            return false;
        }

        location = origin + final + Query(query);
        return true;
    }

    public static bool IsExcluded(string? path)
    {
        var normalized = Normalize(path);
        if (normalized.Equals("/robots.txt", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return IsZone(normalized, "/panel")
            || IsZone(normalized, "/api")
            || IsZone(normalized, "/connect")
            || IsZone(normalized, "/account")
            || IsZone(normalized, "/kb")
            || IsZone(normalized, "/cms");
    }

    public static bool IsPublicPath(string? path)
    {
        var normalized = Normalize(path);
        if (IsExcluded(normalized))
        {
            return false;
        }

        if (normalized.Equals("/sitemap.xml", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (CMSRouteMatcher.TryMatch(normalized, out var route) && route.Kind is not (CmsRouteKind.Share or CmsRouteKind.Preview))
        {
            return true;
        }

        return FirstContentSegment(normalized).Equals("blog", StringComparison.OrdinalIgnoreCase);
    }

    private static string Follow(
        string start,
        IReadOnlyList<CmsPublicCutoverRename>? renamed,
        IReadOnlyDictionary<string, string>? rules,
        string origin)
    {
        var current = start;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { current };
        for (var hop = 0; hop < 8; hop++)
        {
            if (!TryNext(current, renamed, rules, origin, out var next) || !seen.Add(next))
            {
                break;
            }

            current = next;
        }

        return current;
    }

    private static bool TryNext(
        string current,
        IReadOnlyList<CmsPublicCutoverRename>? renamed,
        IReadOnlyDictionary<string, string>? rules,
        string origin,
        out string next)
    {
        next = "";
        string? target = null;
        if (renamed != null)
        {
            foreach (var rename in renamed)
            {
                if (Normalize(rename.From).Equals(current, StringComparison.OrdinalIgnoreCase))
                {
                    target = rename.To;
                    break;
                }
            }
        }

        if (target == null && rules != null)
        {
            foreach (var pair in rules)
            {
                if (Normalize(pair.Key).Equals(current, StringComparison.OrdinalIgnoreCase))
                {
                    target = pair.Value;
                    break;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        // A site path such as /p/about is an absolute file URI on Unix. Only http(s) targets leave the site.
        if (IsHttp(target, out var absolute))
        {
            if (!string.Equals(absolute.Host, HostOnly(origin), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            next = Normalize(absolute.AbsolutePath);
            return !next.Equals(current, StringComparison.OrdinalIgnoreCase);
        }

        next = Normalize(target);
        return !next.Equals(current, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsHttp(string value, out Uri absolute)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var parsed)
            && parsed != null
            && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps))
        {
            absolute = parsed;
            return true;
        }

        absolute = null!;
        return false;
    }

    private static string? Origin(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
        {
            return null;
        }

        return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
    }

    private static string HostOnly(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return "";
        }

        var value = host.Trim();
        if (value.Contains("://", StringComparison.Ordinal) && Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return uri.Host;
        }

        var colon = value.IndexOf(':');
        return colon > 0 ? value[..colon] : value;
    }

    private static string Query(string? query)
    {
        if (string.IsNullOrEmpty(query))
        {
            return "";
        }

        return query.StartsWith('?') ? query : "?" + query;
    }

    public static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var value = path.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute) && !value.StartsWith('/'))
        {
            value = absolute.AbsolutePath;
        }

        var query = value.IndexOfAny(['?', '#']);
        if (query >= 0)
        {
            value = value[..query];
        }

        if (!value.StartsWith('/'))
        {
            value = "/" + value;
        }

        if (value.Length > 1)
        {
            value = value.TrimEnd('/');
        }

        return value.Length == 0 ? "/" : value;
    }

    private static string FirstContentSegment(string path)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return "";
        }

        if (CMSRouteMatcher.IsCultureSegment(segments[0]))
        {
            return segments.Length > 1 ? segments[1] : "";
        }

        return segments[0];
    }

    private static bool IsZone(string path, string zonePrefix) =>
        path.Equals(zonePrefix, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(zonePrefix + "/", StringComparison.OrdinalIgnoreCase);
}
