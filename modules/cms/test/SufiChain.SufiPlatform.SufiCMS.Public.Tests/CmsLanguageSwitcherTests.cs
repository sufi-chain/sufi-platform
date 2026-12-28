using System;
using System.IO;
using System.Linq;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>
/// The language switcher must land on an explicit culture. The default culture's canonical URL is unprefixed
/// and serves that default for every visitor (sufi-chain#943). Every switcher link therefore carries a culture
/// prefix and points at the same page in that culture. The prefixed default culture stays a 200 and canonicalizes
/// back to the unprefixed URL.
/// </summary>
public class CmsLanguageSwitcherTests
{
    private static readonly string[] Enabled = { "fa", "en", "ar", "es" };

    [Fact]
    public void Default_culture_switcher_link_is_prefixed_so_it_actually_switches()
    {
        var links = ResolveAlternates(
            defaultCulture: "en",
            pageCulture: "fa",
            pageUrl: "/fa/p/about",
            ("fa", "/fa/p/about"),
            ("en", "/p/about"),
            ("ar", "/ar/p/about"),
            ("es", "/es/p/about"));

        links.Single(l => l.Culture == "en").Url.ShouldBe("/en/p/about");
    }

    [Fact]
    public void Default_culture_home_switcher_link_is_the_bare_culture_prefix()
    {
        var links = ResolveAlternates(
            defaultCulture: "en",
            pageCulture: "fa",
            pageUrl: "/fa",
            ("fa", "/fa"),
            ("en", "/"));

        links.Single(l => l.Culture == "en").Url.ShouldBe("/en");
    }

    [Fact]
    public void Every_switcher_link_points_at_the_same_page_in_another_culture()
    {
        var links = ResolveAlternates(
            defaultCulture: "en",
            pageCulture: "fa",
            pageUrl: "/fa/blog/hello-world",
            ("fa", "/fa/blog/hello-world"),
            ("en", "/blog/hello-world"),
            ("ar", "/ar/blog/hello-world"),
            ("es", "/es/blog/hello-world"));

        links.Single(l => l.Culture == "fa").Url.ShouldBe("/fa/blog/hello-world");
        links.Single(l => l.Culture == "ar").Url.ShouldBe("/ar/blog/hello-world");
        links.Single(l => l.Culture == "es").Url.ShouldBe("/es/blog/hello-world");
        links.Single(l => l.Culture == "en").Url.ShouldBe("/en/blog/hello-world");

        // Page identity is preserved for every offered culture: stripping the culture prefix yields one path.
        var paths = links.Select(l => StripPrefix(l.Url, l.Culture)).Distinct(StringComparer.Ordinal).ToList();
        paths.ShouldBe(new[] { "/blog/hello-world" });
    }

    [Fact]
    public void Current_culture_is_flagged_and_the_others_are_not()
    {
        var links = ResolveAlternates(
            defaultCulture: "en",
            pageCulture: "es",
            pageUrl: "/es/p/about",
            ("fa", "/fa/p/about"),
            ("en", "/p/about"),
            ("es", "/es/p/about"));

        links.Single(l => l.Culture == "es").IsCurrent.ShouldBeTrue();
        links.Where(l => l.Culture != "es").ShouldAllBe(l => !l.IsCurrent);
    }

    [Fact]
    public void Cultures_without_a_variant_are_not_offered()
    {
        var links = ResolveAlternates(
            defaultCulture: "en",
            pageCulture: "fa",
            pageUrl: "/fa/p/about",
            ("fa", "/fa/p/about"),
            ("de", "/de/p/about"));

        links.Count.ShouldBe(1);
        links[0].Culture.ShouldBe("fa");
    }

    [Fact]
    public void Built_in_alternates_stay_when_the_site_culture_list_omits_them()
    {
        var context = new CmsBlockRenderContext
        {
            Culture = "fa",
            RequestPath = "/fa/p/about",
            Site = new CmsSiteDto
            {
                DefaultCulture = "en",
                Cultures = [new CmsCultureDto { Name = "en", DisplayName = "English" }]
            },
            Page = new CmsPublishedPageDto
            {
                Kind = PageKind.Page,
                Slug = "about",
                Culture = "fa",
                Url = "/fa/p/about",
                Alternates =
                [
                    new CmsAlternateDto { Culture = "fa", Url = "/fa/p/about" },
                    new CmsAlternateDto { Culture = "ar", Url = "/ar/p/about" }
                ]
            }
        };

        var links = CmsLanguageSwitcher.Resolve(context);
        links.Select(link => link.Culture).ShouldBe(new[] { "fa", "ar" });
        links.Single(link => link.Culture == "ar").Url.ShouldBe("/ar/p/about");
    }

    [Fact]
    public void Missing_alternates_fall_back_to_the_built_in_cultures()
    {
        var context = new CmsBlockRenderContext
        {
            Culture = "fa",
            RequestPath = "/p/about",
            Site = new CmsSiteDto { DefaultCulture = "fa", Cultures = [] },
            Page = new CmsPublishedPageDto { Kind = PageKind.Page, Slug = "about", Culture = "fa", Url = "/p/about" }
        };

        var links = CmsLanguageSwitcher.Resolve(context);
        links.Select(link => link.Culture).ShouldBe(new[] { "fa", "en", "ar", "es" });
        links.Single(link => link.Culture == "en").Url.ShouldBe("/en/p/about");
    }

    [Fact]
    public void Preview_does_not_offer_culture_links()
    {
        var context = Context(
            defaultCulture: "en",
            pageCulture: "fa",
            pageUrl: "/fa/p/about",
            isPreview: true,
            ("fa", "/fa/p/about"),
            ("en", "/p/about"));

        CmsLanguageSwitcher.Resolve(context).ShouldBeEmpty();
    }

    [Fact]
    public void Prefixed_default_culture_url_is_served_and_keeps_its_enabled_culture()
    {
        // sufi-chain#359 "/en returns 404": the route matcher yields the culture, and the prefix resolver serves
        // the enabled default culture instead of rejecting it.
        CMSRouteMatcher.TryMatch("/en/p/about", out var route).ShouldBeTrue();
        CMSRouteMatcher.TryMatch("/contact", out var contact).ShouldBeTrue();
        contact.Slug.ShouldBe("contact");
        CMSRouteMatcher.TryMatch("/fa/contact", out var faContact).ShouldBeTrue();
        faContact.Slug.ShouldBe("contact");
        route.Kind.ShouldBe(CmsRouteKind.Page);
        route.Slug.ShouldBe("about");
        route.Culture.ShouldBe("en");

        CmsRouteCulture.ResolvePrefixed(route.Culture, Enabled, "en").ShouldBe("en");
        CmsRouteCulture.ResolvePrefixed("en", Enabled, "en").ShouldBe("en");
    }

    [Theory]
    [InlineData("/", "/en")]
    [InlineData("/p/about", "/en/p/about")]
    [InlineData("/blog/hello", "/en/blog/hello")]
    [InlineData("/search", "/en/search")]
    [InlineData("/en", "/en")]
    [InlineData("/en/p/about", "/en/p/about")]
    public void SwitchLink_prefixes_the_default_culture_and_is_idempotent(string url, string expected)
    {
        CmsUrls.SwitchLink(url, "en", "en").ShouldBe(expected);
    }

    [Theory]
    [InlineData("fa", "/fa/p/about")]
    [InlineData("ar", "/ar/p/about")]
    [InlineData("es", "/es/p/about")]
    public void SwitchLink_keeps_a_non_default_culture_url(string culture, string url)
    {
        CmsUrls.SwitchLink(url, culture, "en").ShouldBe(url);
    }

    [Theory]
    [InlineData("/fa/blog", "en", "/en/blog")]
    [InlineData("/en/fa/blog", "ar", "/ar/blog")]
    [InlineData("/fa/blog?page=2", "en", "/en/blog?page=2")]
    [InlineData("/fa/blog#top", "es", "/es/blog#top")]
    public void SwitchLink_strips_a_stacked_culture_before_prefixing(string url, string culture, string expected)
    {
        CmsUrls.SwitchLink(url, culture, "en").ShouldBe(expected);
    }

    [Fact]
    public void Unknown_public_path_under_a_built_in_culture_is_not_found()
    {
        CMSRouteMatcher.TryMatch("/en/qa-no-such-page", out var route).ShouldBeTrue();
        route.Kind.ShouldBe(CmsRouteKind.NotFound);
        route.Culture.ShouldBe("en");
        CMSRouteMatcher.TryMatch("/health", out _).ShouldBeFalse();
        CMSRouteMatcher.TryMatch("/connect/authorize", out _).ShouldBeFalse();
        CMSRouteMatcher.TryMatch("/api/cms", out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("/en/kb")]
    [InlineData("/en/kb/visitor-support/fa")]
    [InlineData("/fa/forms/support-desk")]
    public void Culture_prefixed_knowledge_base_and_form_routes_are_not_cms_routes(string path)
    {
        CMSRouteMatcher.TryMatch(path, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("", "en")]
    [InlineData("/p/about", "")]
    [InlineData("/p/about", null)]
    public void SwitchLink_returns_the_url_when_it_cannot_prefix(string url, string? culture)
    {
        CmsUrls.SwitchLink(url, culture, "en").ShouldBe(url);
    }

    [Fact]
    public void Switcher_block_builds_its_links_through_the_shared_helper()
    {
        var source = File.ReadAllText(Find(
            "modules/cms/src/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/Blocks/LanguageSwitcherBlock.razor.cs"));

        source.ShouldContain("CmsLanguageSwitcher.Resolve(Context)");
        source.ShouldNotContain("x.Alternate.Url");
    }

    private static IReadOnlyList<CmsLanguageLink> ResolveAlternates(
        string defaultCulture,
        string pageCulture,
        string pageUrl,
        params (string Culture, string Url)[] alternates)
    {
        return CmsLanguageSwitcher.Resolve(Context(defaultCulture, pageCulture, pageUrl, false, alternates));
    }

    private static CmsBlockRenderContext Context(
        string defaultCulture,
        string pageCulture,
        string pageUrl,
        bool isPreview,
        params (string Culture, string Url)[] alternates)
    {
        return new CmsBlockRenderContext
        {
            Culture = pageCulture,
            RequestPath = pageUrl,
            IsPreview = isPreview,
            Site = new CmsSiteDto
            {
                DefaultCulture = defaultCulture,
                Cultures = Enabled
                    .Select(c => new CmsCultureDto { Name = c, DisplayName = c.ToUpperInvariant() })
                    .ToList()
            },
            Page = new CmsPublishedPageDto
            {
                Kind = PageKind.Page,
                Slug = pageUrl.Trim('/'),
                Culture = pageCulture,
                Url = pageUrl,
                Alternates = alternates
                    .Select(a => new CmsAlternateDto { Culture = a.Culture, Url = a.Url })
                    .ToList()
            }
        };
    }

    private static string StripPrefix(string url, string culture)
    {
        var prefix = "/" + culture;
        if (url.Equals(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return "/";
        }

        return url.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase) ? url.Substring(prefix.Length) : url;
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
