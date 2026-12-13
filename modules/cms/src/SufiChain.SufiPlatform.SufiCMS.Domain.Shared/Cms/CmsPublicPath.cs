using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Public CMS documents: <c>/p/{slug}</c> and <c>/blog/{slug}</c>, with an optional culture prefix.
/// Those responses are not stored. A blog index (<c>/blog</c>) is not a document.
/// </summary>
public static class CmsPublicPath
{
    private static readonly HashSet<string> Cultures = new(StringComparer.OrdinalIgnoreCase)
    {
        "fa", "en", "ar", "es"
    };

    public static bool IsDocument(string? path)
    {
        var parts = Parts(path);
        if (parts.Length > 0 && Cultures.Contains(parts[0]))
        {
            parts = parts[1..];
        }

        return parts.Length >= 2
            && (parts[0].Equals("p", StringComparison.OrdinalIgnoreCase)
                || parts[0].Equals("blog", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Draft share links: <c>/cms/share/{token}</c>. They are not stored in the public cache.</summary>
    public static bool IsSharePreview(string? path)
    {
        var parts = Parts(path);
        return parts.Length >= 2 && parts[0].Equals("cms", StringComparison.OrdinalIgnoreCase)
            && parts[1].Equals("share", StringComparison.OrdinalIgnoreCase);
    }

    private static string[] Parts(string? path)
    {
        var value = string.IsNullOrWhiteSpace(path) ? "/" : path.Trim();
        var cut = value.IndexOfAny(['?', '#']);
        if (cut >= 0)
        {
            value = value[..cut];
        }

        return value.Split('/', StringSplitOptions.RemoveEmptyEntries);
    }
}
