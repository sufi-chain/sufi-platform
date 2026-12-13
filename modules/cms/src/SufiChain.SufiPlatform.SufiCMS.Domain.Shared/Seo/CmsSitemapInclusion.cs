using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>
/// Sitemap hygiene. A URL is listed only when the live page may be indexed, has not expired,
/// is not the search results route, and is not the source of an active redirect.
/// </summary>
public static class CmsSitemapInclusion
{
    public static bool Include(string? location, bool noIndex, DateTime? expiresAt, DateTime now, ISet<string>? redirectPaths)
    {
        if (noIndex || CmsSearchPaths.IsSearch(location))
        {
            return false;
        }

        if (expiresAt.HasValue && ToUtc(expiresAt.Value) <= ToUtc(now))
        {
            return false;
        }

        if (redirectPaths != null && redirectPaths.Contains(CmsSearchPaths.Normalize(location)))
        {
            return false;
        }

        return true;
    }

    public static DateTime ToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
