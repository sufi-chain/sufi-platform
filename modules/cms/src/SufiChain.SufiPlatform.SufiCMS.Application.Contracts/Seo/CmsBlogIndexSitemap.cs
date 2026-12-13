namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>
/// Sitemap rows for the blog index when no published blog page is in the page list.
/// The unprefixed URL is the site default culture and <c>x-default</c>.
/// </summary>
public static class CmsBlogIndexSitemap
{
    public static List<SitemapUrlDto> Create(string? defaultCulture, IEnumerable<string>? cultures)
    {
        var locations = CmsBlogIndex.Locations(defaultCulture, cultures);
        var alternates = CmsSitemapAlternates.WithXDefault(
            locations.Select(item => new SitemapAlternateDto { Culture = item.Culture, Location = item.Location }).ToList(),
            string.IsNullOrWhiteSpace(defaultCulture) ? "en" : defaultCulture);
        return locations.Select(item => new SitemapUrlDto
        {
            Location = item.Location,
            Priority = 0.7,
            ChangeFrequency = "weekly",
            Culture = item.Culture,
            Alternates = alternates.Count > 1 ? alternates : new List<SitemapAlternateDto>()
        }).ToList();
    }
}
