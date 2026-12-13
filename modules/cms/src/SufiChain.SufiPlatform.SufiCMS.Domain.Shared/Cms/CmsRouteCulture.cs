using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Decides which enabled culture a <c>/{culture}/...</c> URL prefix serves. The default culture is also
/// served under its prefix (for example <c>/en</c>) so explicit links and the language switcher never 404;
/// the canonical URL for the default culture stays unprefixed.
/// </summary>
public static class CmsRouteCulture
{
    /// <summary>Cultures the public site can address even when a host's EnabledCultures row is incomplete.</summary>
    public static readonly string[] BuiltInCultures = ["fa", "en", "ar", "es"];

    public static string? ResolvePrefixed(string? routeCulture, IEnumerable<string> enabledCultures, string? defaultCulture)
    {
        if (string.IsNullOrWhiteSpace(routeCulture) || enabledCultures == null)
        {
            return null;
        }

        var match = enabledCultures.FirstOrDefault(c => string.Equals(c, routeCulture, StringComparison.OrdinalIgnoreCase));
        return match ?? BuiltInCultures.FirstOrDefault(c => string.Equals(c, routeCulture, StringComparison.OrdinalIgnoreCase));
    }
}