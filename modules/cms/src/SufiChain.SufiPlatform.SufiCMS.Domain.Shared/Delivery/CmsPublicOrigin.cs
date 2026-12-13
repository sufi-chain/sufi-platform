using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Rewrites a public URL onto this tenant's origin. A host that is not in the allowed set is never left in place.
/// </summary>
public static class CmsPublicOrigin
{
    public static string Rewrite(string? url, string origin, IReadOnlyCollection<string>? allowedHosts)
    {
        var root = origin.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(url))
        {
            return root + "/";
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute)
            && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            if (allowedHosts != null && allowedHosts.Any(host => string.Equals(host, absolute.Host, StringComparison.OrdinalIgnoreCase)))
            {
                return root + absolute.PathAndQuery;
            }

            return root + absolute.AbsolutePath + absolute.Query;
        }

        var path = url.StartsWith('/') ? url : "/" + url;
        return root + path;
    }
}

/// <summary>Preview and live links belong on the tenant public origin. With no host configured the path stays relative.</summary>
public static class CmsPreviewShareUrl
{
    public static bool IsAbsolute(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var absolute)
        && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps);

    public static string OnPublicOrigin(string relativePath, IReadOnlyList<string>? publicHosts, string? fallbackOrigin = null)
    {
        var host = FirstPublicHost(publicHosts);
        if (host != null)
        {
            return CmsPublicOrigin.Rewrite(relativePath, "https://" + host.Trim().TrimEnd('/'), publicHosts);
        }

        if (Uri.TryCreate(fallbackOrigin?.Trim(), UriKind.Absolute, out var origin)
            && (origin.Scheme == Uri.UriSchemeHttp || origin.Scheme == Uri.UriSchemeHttps)
            && !IsEditorHost(origin.Host))
        {
            return CmsPublicOrigin.Rewrite(relativePath, origin.GetLeftPart(UriPartial.Authority), publicHosts);
        }

        return relativePath;
    }

    private static string? FirstPublicHost(IReadOnlyList<string>? publicHosts)
    {
        if (publicHosts == null)
        {
            return null;
        }

        foreach (var candidate in publicHosts)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            var host = candidate.Trim();
            if (host.Contains("://", StringComparison.Ordinal))
            {
                host = Uri.TryCreate(host, UriKind.Absolute, out var absolute) ? absolute.Host : host;
            }

            if (!IsEditorHost(host))
            {
                return host.TrimEnd('/');
            }
        }

        return null;
    }

    private static bool IsEditorHost(string host)
    {
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var dot = host.IndexOf('.');
        var label = dot < 0 ? host : host[..dot];
        return label.Equals("console", StringComparison.OrdinalIgnoreCase)
            || label.Equals("panel", StringComparison.OrdinalIgnoreCase)
            || label.Equals("app", StringComparison.OrdinalIgnoreCase)
            || label.Equals("platform", StringComparison.OrdinalIgnoreCase);
    }
}
