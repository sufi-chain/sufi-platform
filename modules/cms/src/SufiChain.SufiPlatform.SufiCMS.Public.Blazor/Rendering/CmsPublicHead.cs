using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;

/// <summary>Builds head output for public pages: design-token variables and JSON-LD.</summary>
public static class CmsPublicHead
{
    private static readonly Regex TokenName = new("^--[A-Za-z0-9_-]{1,80}$", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions JsonLdOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    private static readonly Regex EditorIdAttribute = new(@"\sdata-cms-id=""[^""]*""", RegexOptions.Compiled);

    /// <summary>
    /// <c>:root</c> custom properties from the flat token map. Values that could leave the declaration
    /// (<c>; { } &lt; &gt; \</c>) are dropped rather than escaped.
    /// </summary>
    public static string BuildTokenStyle(string? designTokensJson)
    {
        if (string.IsNullOrWhiteSpace(designTokensJson))
        {
            return string.Empty;
        }

        var css = new StringBuilder();
        try
        {
            using var document = JsonDocument.Parse(designTokensJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return string.Empty;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                var value = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    _ => null
                };

                if (!TokenName.IsMatch(property.Name) || string.IsNullOrWhiteSpace(value) || value.IndexOfAny([';', '{', '}', '<', '>', '\\']) >= 0)
                {
                    continue;
                }

                css.Append(property.Name).Append(':').Append(value.Trim()).Append(';');
            }
        }
        catch (JsonException)
        {
            return string.Empty;
        }

        return css.Length == 0 ? string.Empty : "<style data-cms-tokens>:root{" + css + "}</style>";
    }

    public static string StripEditorIds(string? html) =>
        string.IsNullOrEmpty(html) ? string.Empty : EditorIdAttribute.Replace(html, string.Empty);

    /// <summary>Organization and WebSite for every page, BlogPosting for posts, and a BreadcrumbList.</summary>
    public static string BuildJsonLd(CmsSiteDto site, CmsPublishedPageDto page, Func<string?, string> absoluteUrl, string homeLabel, string blogLabel)
    {
        var home = absoluteUrl(CmsUrls.Localize("/", page.Culture, site.DefaultCulture));
        var siteName = string.IsNullOrWhiteSpace(site.Identity.Name) ? null : site.Identity.Name;
        var organization = new Dictionary<string, object?>
        {
            ["@type"] = "Organization",
            ["@id"] = absoluteUrl("/") + "#organization",
            ["name"] = siteName,
            ["url"] = absoluteUrl("/"),
            ["logo"] = string.IsNullOrWhiteSpace(site.Identity.LogoUrl) ? null : absoluteUrl(site.Identity.LogoUrl)
        };

        var website = new Dictionary<string, object?>
        {
            ["@type"] = "WebSite",
            ["@id"] = absoluteUrl("/") + "#website",
            ["name"] = siteName,
            ["url"] = home,
            ["inLanguage"] = page.Culture,
            ["publisher"] = new Dictionary<string, object?> { ["@id"] = absoluteUrl("/") + "#organization" },
            ["potentialAction"] = new Dictionary<string, object?>
            {
                ["@type"] = "SearchAction",
                ["target"] = absoluteUrl(CmsUrls.Localize(CmsUrls.SearchPath, page.Culture, site.DefaultCulture)) + "?q={search_term_string}",
                ["query-input"] = "required name=search_term_string"
            }
        };

        var graph = new List<object> { Compact(organization), Compact(website) };
        var pageUrl = absoluteUrl(page.Url);
        if (page.Kind == PageKind.Post)
        {
            graph.Add(Compact(new Dictionary<string, object?>
            {
                ["@type"] = "BlogPosting",
                ["headline"] = page.Title,
                ["description"] = page.MetaDescription ?? page.Excerpt,
                ["image"] = string.IsNullOrWhiteSpace(page.OgImageUrl) ? null : absoluteUrl(page.OgImageUrl),
                ["datePublished"] = page.PublishedAt?.ToString("O"),
                ["dateModified"] = (page.LastModifiedAt ?? page.PublishedAt)?.ToString("O"),
                ["inLanguage"] = page.Culture,
                ["keywords"] = page.Tags.Count == 0 ? null : string.Join(", ", page.Tags),
                ["mainEntityOfPage"] = pageUrl,
                ["publisher"] = new Dictionary<string, object?> { ["@id"] = absoluteUrl("/") + "#organization" }
            }));
        }

        var crumbs = BuildCrumbs(site, page, absoluteUrl, homeLabel, blogLabel);

        if (crumbs.Count > 0)
        {
            graph.Add(new Dictionary<string, object?>
            {
                ["@type"] = "BreadcrumbList",
                ["itemListElement"] = crumbs.Select((crumb, index) => new Dictionary<string, object?>
                {
                    ["@type"] = "ListItem",
                    ["position"] = index + 1,
                    ["name"] = crumb.Name,
                    ["item"] = crumb.Url
                }).ToList()
            });
        }

        var json = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@graph"] = graph
        }, JsonLdOptions);

        return "<script type=\"application/ld+json\">" + json + "</script>";
    }

    public static List<(string Name, string Url)> BuildCrumbs(
        CmsSiteDto site,
        CmsPublishedPageDto page,
        Func<string?, string> localize,
        string homeLabel,
        string blogLabel)
    {
        var home = localize(CmsUrls.Localize("/", page.Culture, site.DefaultCulture));
        var crumbs = new List<(string Name, string Url)> { (homeLabel, home) };
        if (page.Kind == PageKind.Post)
        {
            crumbs.Add((blogLabel, localize(CmsUrls.Localize(CmsUrls.BlogPath, page.Culture, site.DefaultCulture))));
        }

        var pageUrl = localize(page.Url);
        if (!string.Equals(pageUrl, home, StringComparison.OrdinalIgnoreCase))
        {
            crumbs.Add((page.Title, pageUrl));
        }

        return crumbs;
    }

    private static Dictionary<string, object?> Compact(Dictionary<string, object?> values)
    {
        foreach (var key in values.Where(pair => pair.Value == null).Select(pair => pair.Key).ToList())
        {
            values.Remove(key);
        }

        return values;
    }
}
