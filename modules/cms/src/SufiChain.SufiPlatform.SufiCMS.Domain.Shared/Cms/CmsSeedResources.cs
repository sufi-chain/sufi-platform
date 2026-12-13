using System.IO;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Reads embedded seed files (HTML, CSS, JSON) shipped under <c>Seed/</c>.
/// </summary>
public static class CmsSeedResources
{
    public const string SiteCss = "site.css";
    public const string SiteJs = "site.js";
    public const string DesignTokens = "design-tokens.json";
    public const string Home = "home.html";
    public const string BlogPostTemplate = "blog-post-template.html";
    public const string NotFound = "not-found.html";
    public const string SiteHeader = "site-header.html";
    public const string SiteFooter = "site-footer.html";
    public const string SectionHero = "section-hero.html";
    public const string SectionFeatures = "section-features.html";
    public const string SectionCta = "section-cta.html";

    /// <summary>
    /// Reads <c>Seed/{culture}/{file}</c> when that file exists, otherwise the shared seed file.
    /// </summary>
    public static string Read(string relativePath, string? culture)
    {
        if (!string.IsNullOrWhiteSpace(culture))
        {
            var localized = Read(culture.Trim() + "/" + relativePath);
            if (localized.Length > 0)
            {
                return localized;
            }
        }

        return Read(relativePath);
    }

    public static string Read(string relativePath)
    {
        var assembly = typeof(CmsSeedResources).Assembly;
        var suffix = ".Seed." + relativePath.Replace('/', '.').Replace('\\', '.');
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(resource => resource.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        if (name == null)
        {
            return string.Empty;
        }

        using var stream = assembly.GetManifestResourceStream(name);
        if (stream == null)
        {
            return string.Empty;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
