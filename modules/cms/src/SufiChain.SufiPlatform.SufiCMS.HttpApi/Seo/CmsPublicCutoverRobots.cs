namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>
/// Go-live robots keep the old public paths crawlable so Google can fetch the console 301s.
/// <see cref="Phase3Body"/> (<c>Disallow: /</c>) is the later phase, after rc.1, and <see cref="Select"/> does not return it.
/// </summary>
public static class CmsPublicCutoverRobots
{
    public const bool Phase3Active = false;

    public const string Phase3Body = "User-agent: *\nDisallow: /\n";

    private static readonly string[] AllowLines =
    [
        "Allow: /",
        "Allow: /p/",
        "Allow: /blog",
        "Allow: /category/",
        "Allow: /search",
        "Allow: /sitemap.xml"
    ];

    private static readonly string[] PublicPrefixes = ["/", "/p/", "/blog", "/category/", "/search", "/sitemap.xml"];

    public static string Select(string? stored)
    {
        var body = stored ?? "";
        if (!BlocksPublicPath(body))
        {
            return body;
        }

        var kept = new List<string>();
        foreach (var raw in body.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (TryDisallowPath(raw, out var disallow) && Blocks(disallow))
            {
                continue;
            }

            kept.Add(raw);
        }

        foreach (var allow in AllowLines)
        {
            if (!kept.Any(line => line.Trim().Equals(allow, StringComparison.OrdinalIgnoreCase)))
            {
                kept.Add(allow);
            }
        }

        return string.Join("\n", kept).TrimEnd() + "\n";
    }

    public static string PointSitemapAt(string body, string publicOrigin)
    {
        if (string.IsNullOrWhiteSpace(publicOrigin) || !Uri.TryCreate(publicOrigin.Trim(), UriKind.Absolute, out var origin))
        {
            return body;
        }

        var target = "Sitemap: " + origin.GetLeftPart(UriPartial.Authority).TrimEnd('/') + "/sitemap.xml";
        var lines = body.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim().StartsWith("Sitemap:", StringComparison.OrdinalIgnoreCase))
            {
                lines[i] = target;
            }
        }

        return string.Join("\n", lines);
    }

    private static bool BlocksPublicPath(string body)
    {
        foreach (var line in body.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (TryDisallowPath(line, out var disallow) && Blocks(disallow))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Blocks(string disallow)
    {
        foreach (var prefix in PublicPrefixes)
        {
            if (prefix.StartsWith(disallow, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryDisallowPath(string line, out string path)
    {
        path = "";
        var trimmed = line.Trim();
        if (!trimmed.StartsWith("Disallow:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        path = trimmed["Disallow:".Length..].Trim();
        if (path.Length == 0)
        {
            return false;
        }

        if (!path.StartsWith('/'))
        {
            path = "/" + path;
        }

        return true;
    }
}
