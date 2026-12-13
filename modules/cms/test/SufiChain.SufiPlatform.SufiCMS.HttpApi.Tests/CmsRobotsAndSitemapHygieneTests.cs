using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsRobotsAndSitemapHygieneTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Served_robots_add_the_sitemap_line_and_disallow_search_in_every_built_in_culture()
    {
        var body = CmsRobotsDocument.Apply("User-agent: *\nAllow: /\n", "https://sufichain.com/sitemap.xml", disallowSearch: true);

        body.ShouldContain("Allow: /");
        body.ShouldContain("Sitemap: https://sufichain.com/sitemap.xml");
        body.ShouldContain("Disallow: /search");
        body.ShouldContain("Disallow: /fa/search");
        body.ShouldContain("Disallow: /en/search");
        body.ShouldContain("Disallow: /ar/search");
        body.ShouldContain("Disallow: /es/search");
        Count(body, "Sitemap:").ShouldBe(1);
        Count(body, "Disallow: /search").ShouldBe(1);

        var again = CmsRobotsDocument.Apply(body, "https://sufichain.com/sitemap.xml", disallowSearch: true, extraCultures: new[] { "de" });
        Count(again, "Sitemap:").ShouldBe(1);
        again.ShouldContain("Disallow: /de/search");
        again.ShouldContain("Sitemap: https://sufichain.com/sitemap.xml");
    }

    [Fact]
    public void Cutover_robots_keep_search_allowed_while_production_delivery_disallows_it()
    {
        var stored = "User-agent: *\nAllow: /\n";
        var cutover = CmsPublicCutoverRobots.Select(stored);
        var served = CmsRobotsDocument.Apply(cutover, "https://console.sufichain.com/sitemap.xml", disallowSearch: false);
        served = CmsPublicCutoverRobots.PointSitemapAt(served, "https://sufichain.com");
        served.ShouldContain("Sitemap: https://sufichain.com/sitemap.xml");
        served.ShouldNotContain("Disallow: /search");

        var production = CmsDeliveryRobots.Build(stored, "Production", "sufichain.com");
        production.NoIndex.ShouldBeFalse();
        production.Body.ShouldContain("Disallow: /search");
        production.Body.ShouldContain("Sitemap: https://sufichain.com/sitemap.xml");
        CmsDeliveryRobots.Build(stored, "Staging", "stage.sufichain.com").Body.ShouldBe(CmsDeliveryRobots.DisallowAll);
    }

    [Fact]
    public void Search_paths_cover_every_culture_and_leave_content_urls_alone()
    {
        CmsSearchPaths.IsSearch("/search").ShouldBeTrue();
        CmsSearchPaths.IsSearch("/fa/search").ShouldBeTrue();
        CmsSearchPaths.IsSearch("/en/search").ShouldBeTrue();
        CmsSearchPaths.IsSearch("/ar/search/").ShouldBeTrue();
        CmsSearchPaths.IsSearch("/es/search?q=chain").ShouldBeTrue();
        CmsSearchPaths.IsSearch("/p/about").ShouldBeFalse();
        CmsSearchPaths.IsSearch("/p/search").ShouldBeFalse();
        CmsSearchPaths.IsSearch("/blog/search").ShouldBeFalse();
        CmsSearchPaths.IsSearch("/category/search").ShouldBeFalse();
    }

    [Fact]
    public void Sitemap_omits_published_noindex_redirects_expired_pages_and_search()
    {
        var redirects = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            CmsSearchPaths.Normalize("/p/hooshvares"),
            CmsSearchPaths.Normalize("https://sufichain.com/fa/p/hooshvares")
        };

        CmsSitemapInclusion.Include("/p/about", noIndex: false, expiresAt: null, Now, redirects).ShouldBeTrue();
        CmsSitemapInclusion.Include("/p/helpdesk-v2", noIndex: true, expiresAt: null, Now, redirects).ShouldBeFalse();
        CmsSitemapInclusion.Include("/fa/p/helpdesk-v2", noIndex: true, expiresAt: null, Now, redirects).ShouldBeFalse();
        CmsSitemapInclusion.Include("/fa/p/landing-hero", noIndex: true, expiresAt: null, Now, redirects).ShouldBeFalse();
        CmsSitemapInclusion.Include("/p/hooshvares", noIndex: false, expiresAt: null, Now, redirects).ShouldBeFalse();
        CmsSitemapInclusion.Include("/fa/p/hooshvares", noIndex: false, expiresAt: null, Now, redirects).ShouldBeFalse();
        CmsSitemapInclusion.Include("/p/ai-infra", noIndex: false, expiresAt: null, Now, redirects).ShouldBeTrue();
        CmsSitemapInclusion.Include("/search", noIndex: false, expiresAt: null, Now, redirects).ShouldBeFalse();
        CmsSitemapInclusion.Include("/fa/search", noIndex: false, expiresAt: null, Now, redirects).ShouldBeFalse();
        CmsSitemapInclusion.Include("/p/sale", noIndex: false, Now.AddMinutes(-1), Now, redirects).ShouldBeFalse();
        CmsSitemapInclusion.Include("/p/soon", noIndex: false, Now.AddDays(1), Now, redirects).ShouldBeTrue();
    }

    private static int Count(string text, string value)
    {
        var count = 0;
        var start = 0;
        while ((start = text.IndexOf(value, start, StringComparison.Ordinal)) >= 0)
        {
            count++;
            start += value.Length;
        }

        return count;
    }
}
