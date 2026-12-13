using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>
/// CORS for public media. A tenant's own public hosts are allowed.
/// A configured <c>*</c> is ignored, and credentials are never sent with that header.
/// </summary>
public static class CmsPublicFontCors
{
    public const bool AllowCredentials = false;

    public static bool Allows(string? origin, IEnumerable<string>? publicHosts, IEnumerable<string>? configuredOrigins)
    {
        if (string.IsNullOrWhiteSpace(origin))
        {
            return false;
        }

        var request = origin.Trim().TrimEnd('/');
        if (request == "*")
        {
            return false;
        }

        foreach (var host in publicHosts ?? Array.Empty<string>())
        {
            var normalized = CmsPublicHosts.Normalize(host);
            if (normalized == null)
            {
                continue;
            }

            if (string.Equals("https://" + normalized, request, StringComparison.OrdinalIgnoreCase)
                || string.Equals("http://" + normalized, request, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        foreach (var item in configuredOrigins ?? Array.Empty<string>())
        {
            var candidate = item?.Trim();
            if (string.IsNullOrEmpty(candidate) || candidate == "*")
            {
                continue;
            }

            if (string.Equals(candidate.TrimEnd('/'), request, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
