using System;
using System.Collections.Generic;
using System.Globalization;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Schedule boundaries (publish at, expires at) change the delivery stamp and cap Cache-Control.
/// </summary>
public static class CmsScheduleFreshness
{
    /// <summary>Published delivery responses already used this max-age. A schedule boundary can only shorten it.</summary>
    public const int PublishedMaxAgeSeconds = 60;

    public static long Epoch(DateTime now, IEnumerable<DateTime>? boundaries)
    {
        long epoch = 0;
        if (boundaries == null)
        {
            return epoch;
        }

        foreach (var boundary in boundaries)
        {
            if (boundary <= now && boundary.Ticks > epoch)
            {
                epoch = boundary.Ticks;
            }
        }

        return epoch;
    }

    public static string EpochToken(DateTime now, IEnumerable<DateTime>? boundaries) =>
        Epoch(now, boundaries).ToString(CultureInfo.InvariantCulture);

    public static DateTime? Next(DateTime now, IEnumerable<DateTime>? boundaries)
    {
        DateTime? next = null;
        if (boundaries == null)
        {
            return null;
        }

        foreach (var boundary in boundaries)
        {
            if (boundary > now && (next == null || boundary < next.Value))
            {
                next = boundary;
            }
        }

        return next;
    }

    /// <summary>
    /// max-age never extends past <paramref name="nextBoundary"/>. A null boundary keeps the configured age.
    /// </summary>
    public static int CapMaxAge(int configuredMaxAge, DateTime now, DateTime? nextBoundary)
    {
        if (configuredMaxAge < 0)
        {
            configuredMaxAge = 0;
        }

        if (nextBoundary == null || nextBoundary.Value <= now)
        {
            return configuredMaxAge;
        }

        var seconds = (nextBoundary.Value - now).TotalSeconds;
        var capped = (int)Math.Floor(seconds);
        if (capped < 1)
        {
            return 0;
        }

        return Math.Min(configuredMaxAge, capped);
    }

    public static string CacheControl(int configuredMaxAge, DateTime now, DateTime? nextBoundary) =>
        "public, max-age=" + CapMaxAge(configuredMaxAge, now, nextBoundary).ToString(CultureInfo.InvariantCulture);
}
