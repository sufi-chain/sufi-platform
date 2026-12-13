namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Host names that the public site answers for. An empty list means rc.1: the host tenant serves the request host.
/// </summary>
public static class CmsPublicHosts
{
    public static string? Normalize(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        var value = host.Trim();
        if (value.Contains("://", StringComparison.Ordinal) && Uri.TryCreate(value, UriKind.Absolute, out var absolute))
        {
            value = absolute.Host;
        }

        var slash = value.IndexOf('/');
        if (slash >= 0)
        {
            value = value[..slash];
        }

        var colon = value.IndexOf(':');
        if (colon >= 0)
        {
            value = value[..colon];
        }

        value = value.Trim().TrimEnd('.').ToLowerInvariant();
        return value.Length == 0 ? null : value;
    }

    public static IReadOnlyList<string> NormalizeMany(IEnumerable<string>? hosts)
    {
        if (hosts == null)
        {
            return Array.Empty<string>();
        }

        return hosts
            .Select(Normalize)
            .Where(host => !string.IsNullOrEmpty(host))
            .Select(host => host!)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Empty <paramref name="publicHosts"/> matches every host (rc.1 host tenant). A missing request host also matches.
    /// </summary>
    public static bool Matches(string? host, IReadOnlyList<string>? publicHosts)
    {
        if (publicHosts == null || publicHosts.Count == 0)
        {
            return true;
        }

        var normalized = Normalize(host);
        if (string.IsNullOrEmpty(normalized))
        {
            return true;
        }

        return publicHosts.Any(item => string.Equals(item, normalized, StringComparison.OrdinalIgnoreCase));
    }
}
