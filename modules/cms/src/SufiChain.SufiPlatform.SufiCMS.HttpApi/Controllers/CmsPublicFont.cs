namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

/// <summary>Content type for a public cms-media file. Font extensions win over octet-stream.</summary>
public static class CmsPublicFont
{
    public static string ContentType(string? fileName, string? mimeType)
    {
        var fromName = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant() switch
        {
            ".woff2" => "font/woff2",
            ".woff" => "font/woff",
            ".ttf" => "font/ttf",
            ".otf" => "font/otf",
            _ => null
        };

        if (string.IsNullOrWhiteSpace(mimeType)
            || mimeType.Contains("octet-stream", StringComparison.OrdinalIgnoreCase))
        {
            return fromName ?? "application/octet-stream";
        }

        return mimeType.Trim();
    }
}
