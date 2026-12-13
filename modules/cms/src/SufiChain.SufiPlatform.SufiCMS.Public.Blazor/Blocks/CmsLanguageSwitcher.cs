using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>One language option in the switcher: the culture, its display name, its URL, and whether it is current.</summary>
public sealed record CmsLanguageLink(string Culture, string Name, string Url, bool IsCurrent);

/// <summary>
/// Builds the public language-switcher links from the current page's alternates (sufi-chain#359). Cultures without a
/// variant are not offered, and the current culture is marked instead of linked. The default culture's canonical URL
/// is unprefixed and follows the visitor cookie, so its link is prefixed explicitly and points at the same page.
/// </summary>
public static class CmsLanguageSwitcher
{
    public static IReadOnlyList<CmsLanguageLink> Resolve(CmsBlockRenderContext context)
    {
        if (context.IsPreview)
        {
            return Array.Empty<CmsLanguageLink>();
        }

        var page = context.Page;
        var defaultCulture = context.Site.DefaultCulture;
        var result = new List<CmsLanguageLink>();
        if (page != null)
        {
            foreach (var alternate in page.Alternates)
            {
                var culture = context.Site.Cultures.FirstOrDefault(c =>
                    string.Equals(c.Name, alternate.Culture, StringComparison.OrdinalIgnoreCase));
                var builtIn = CmsRouteCulture.BuiltInCultures.FirstOrDefault(c =>
                    string.Equals(c, alternate.Culture, StringComparison.OrdinalIgnoreCase));
                if (culture == null && builtIn == null)
                {
                    continue;
                }

                var name = culture == null
                    ? alternate.Culture
                    : string.IsNullOrWhiteSpace(culture.DisplayName) ? culture.Name : culture.DisplayName;
                var code = culture?.Name ?? builtIn ?? alternate.Culture;
                result.Add(new CmsLanguageLink(
                    code,
                    name,
                    CmsUrls.SwitchLink(alternate.Url, code, defaultCulture),
                    string.Equals(code, page.Culture, StringComparison.OrdinalIgnoreCase)));
            }
        }

        return result.Count > 0 ? result : BuiltInLinks(context);
    }

    private static IReadOnlyList<CmsLanguageLink> BuiltInLinks(CmsBlockRenderContext context)
    {
        var current = string.IsNullOrWhiteSpace(context.Culture) ? context.Site.DefaultCulture : context.Culture;
        var path = string.IsNullOrWhiteSpace(context.RequestPath) ? "/" : context.RequestPath!;
        var result = new List<CmsLanguageLink>();
        foreach (var culture in CmsRouteCulture.BuiltInCultures)
        {
            var known = context.Site.Cultures.FirstOrDefault(c =>
                string.Equals(c.Name, culture, StringComparison.OrdinalIgnoreCase));
            result.Add(new CmsLanguageLink(
                culture,
                string.IsNullOrWhiteSpace(known?.DisplayName) ? culture : known!.DisplayName,
                ForCulture(path, culture),
                string.Equals(culture, current, StringComparison.OrdinalIgnoreCase)));
        }

        return result;
    }

    private static string ForCulture(string path, string culture)
    {
        var stripped = string.IsNullOrWhiteSpace(path) ? "/" : path;
        foreach (var known in CmsRouteCulture.BuiltInCultures)
        {
            var prefix = "/" + known;
            if (stripped.Equals(prefix, StringComparison.OrdinalIgnoreCase))
            {
                stripped = "/";
                break;
            }

            if (stripped.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
            {
                stripped = stripped[prefix.Length..];
                break;
            }
        }

        if (stripped.Length == 0)
        {
            stripped = "/";
        }

        return stripped == "/" ? "/" + culture : "/" + culture + stripped;
    }
}
