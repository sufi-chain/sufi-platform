using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.Branding.Settings;

/// <summary>
/// Resolves a branding logo URL. A file-manager download that is not in the current
/// tenant store is replaced with the static default so the browser does not request it.
/// </summary>
public static class BrandingLogoUrls
{
    public const string DefaultPath = "/sufi-chain-logo.png";

    private static readonly Regex FileItemDownload = new(
        @"/api/file-manager/file-items/(?<id>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}|[0-9a-fA-F]{32})/download(?=$|[?#])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool TryGetFileItemId(string? logoUrl, out Guid fileItemId)
    {
        fileItemId = default;
        if (string.IsNullOrWhiteSpace(logoUrl))
        {
            return false;
        }

        var match = FileItemDownload.Match(logoUrl);
        return match.Success && Guid.TryParse(match.Groups["id"].Value, out fileItemId);
    }

    public static string? Resolve(string? configuredUrl, Func<Guid, bool> fileExists)
    {
        if (string.IsNullOrWhiteSpace(configuredUrl))
        {
            return null;
        }

        var trimmed = configuredUrl.Trim();
        if (!TryGetFileItemId(trimmed, out var fileItemId))
        {
            return trimmed;
        }

        return fileExists(fileItemId) ? trimmed : DefaultPath;
    }
}

/// <summary>
/// Remembers each configured logo URL for the current scope so a missing file is checked once.
/// </summary>
public sealed class BrandingLogoUrlCache
{
    private readonly ConcurrentDictionary<string, string> _resolved = new(StringComparer.Ordinal);

    public string? Resolve(string? configuredUrl, Func<Guid, bool> fileExists)
    {
        if (string.IsNullOrWhiteSpace(configuredUrl))
        {
            return null;
        }

        return _resolved.GetOrAdd(configuredUrl, url => BrandingLogoUrls.Resolve(url, fileExists)!);
    }
}
