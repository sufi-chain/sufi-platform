using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// The built-in search results route. It is not a content page, so every culture stays out of the index.
/// </summary>
public static class CmsSearchPaths
{
    private static readonly HashSet<string> ReservedFirstSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "blog", "category", "cms", "panel", "account", "kb", "api", "connect", "swagger"
    };

    public static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var value = path.Trim();
        if (value.Contains("://", StringComparison.Ordinal) && Uri.TryCreate(value, UriKind.Absolute, out var absolute))
        {
            value = absolute.AbsolutePath;
        }

        var cut = value.IndexOfAny(new[] { '?', '#' });
        if (cut >= 0)
        {
            value = value[..cut];
        }

        if (!value.StartsWith("/", StringComparison.Ordinal))
        {
            value = "/" + value;
        }

        if (value.Length > 1)
        {
            value = value.TrimEnd('/');
        }

        return value.Length == 0 ? "/" : value;
    }

    public static bool IsSearch(string? path)
    {
        var normalized = Normalize(path);
        if (normalized.Equals(CmsUrls.SearchPath, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var slash = normalized.IndexOf('/', 1);
        if (slash <= 1 || slash != normalized.LastIndexOf('/'))
        {
            return false;
        }

        var culture = normalized[1..slash];
        var tail = normalized[slash..];
        if (!tail.Equals(CmsUrls.SearchPath, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (ReservedFirstSegments.Contains(culture))
        {
            return false;
        }

        return culture.Length is >= 2 and <= 20 && IsCultureToken(culture);
    }

    public static IEnumerable<string> DisallowPaths(IEnumerable<string>? extraCultures = null)
    {
        yield return CmsUrls.SearchPath;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var culture in CmsRouteCulture.BuiltInCultures)
        {
            if (seen.Add(culture))
            {
                yield return "/" + culture.ToLowerInvariant() + CmsUrls.SearchPath;
            }
        }

        if (extraCultures == null)
        {
            yield break;
        }

        foreach (var culture in extraCultures)
        {
            if (string.IsNullOrWhiteSpace(culture))
            {
                continue;
            }

            var token = culture.Trim().Trim('/');
            if (token.Length is < 2 or > 20 || !IsCultureToken(token) || !seen.Add(token))
            {
                continue;
            }

            yield return "/" + token.ToLowerInvariant() + CmsUrls.SearchPath;
        }
    }

    private static bool IsCultureToken(string value)
    {
        foreach (var character in value)
        {
            if (character is not (>= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-'))
            {
                return false;
            }
        }

        return true;
    }
}
