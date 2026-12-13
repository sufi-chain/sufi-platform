using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsDeliveryContractTests
{
    private static readonly string[] Cultures = ["en", "fa"];

    [Fact]
    public void Culture_branding_falls_back_to_the_default_culture_and_never_to_fa()
    {
        var map = CmsCultureBranding.ParseMap("{\"fa\":\"فارسی\",\"en\":\"English\"}");
        CmsCultureBranding.ParseMap("{").ShouldBeEmpty();
        CmsCultureBranding.ParseMap("[\"fa\"]").ShouldBeEmpty();

        var requested = CmsCultureBranding.Resolve("fa", "en", map, "Plain");
        requested.Value.ShouldBe("فارسی");
        requested.UsedDefaultCultureFallback.ShouldBeFalse();

        var fromDefault = CmsCultureBranding.Resolve("ar", "en", map, "Plain");
        fromDefault.Value.ShouldBe("English");
        fromDefault.UsedDefaultCultureFallback.ShouldBeTrue();

        var unlocalized = CmsCultureBranding.Resolve("ar", "de", map, "Plain");
        unlocalized.Value.ShouldBe("Plain");
        unlocalized.UsedDefaultCultureFallback.ShouldBeFalse();

        var empty = CmsCultureBranding.Resolve("ar", "de", map, "  ");
        empty.Value.ShouldBeNull();
    }

    [Fact]
    public void Public_chrome_keeps_a_visible_brand_and_home_menu_targets()
    {
        CmsPublicChrome.VisibleBrandName("  Sufi  ", "Sufi Chain").ShouldBe("Sufi");
        CmsPublicChrome.VisibleBrandName(" ", null).ShouldBe(CmsPublicChrome.FallbackBrandName);
        CmsPublicChrome.VisibleBrandName(null, "Public:BrandName").ShouldBe(CmsPublicChrome.FallbackBrandName);
        CmsPublicChrome.VisibleBrandName(null, "زنجیره صوفی").ShouldBe("زنجیره صوفی");

        var home = "<section class=\"cms-section\"><h1>Home</h1></section>";
        var stamped = CmsPublicChrome.InsertMissingHomeAnchors(home);
        foreach (var id in CmsPublicChrome.HomeAnchorIds)
        {
            CmsPublicChrome.ContainsAnchor(stamped, id).ShouldBeTrue();
        }

        CmsPublicChrome.InsertMissingHomeAnchors(stamped).ShouldBe(stamped);

        var footer = """
            <footer class="cms-footer">
              <nav class="cms-nav cms-nav--stack" aria-label="Footer">
                <cms-block name="menu"></cms-block>
              </nav>
            </footer>
            """;
        CmsPublicChrome.InsertFooterPageLinks(footer, "About", "Contact", "Blog").ShouldBe(footer);
        var duplicated = footer.Replace(
            "</cms-block>",
            "</cms-block>\n<ul class=\"cms-footer-pages\"><li><a href=\"/p/about\">About</a></li></ul>",
            StringComparison.Ordinal);
        var cleaned = CmsPublicChrome.InsertFooterPageLinks(duplicated, "About", "Contact", "Blog");
        cleaned.ShouldNotContain("cms-footer-pages");
        cleaned.ShouldContain("cms-block name=\"menu\"");
        CmsPublicChrome.InsertFooterPageLinks(cleaned, "About", "Contact", "Blog").ShouldBe(cleaned);
        CmsPublicChrome.InsertFooterPageLinks("<p>custom</p>", "About", "Contact", "Blog").ShouldBe("<p>custom</p>");

        var header = "<header class=\"cms-header\"><details class=\"cms-nav-toggle\"><summary>Menu</summary><nav class=\"cms-nav\"><a href=\"/#foundation\">Home</a></nav></details><cms-block name=\"language.switcher\"></cms-block></header>";
        var released = CmsPublicChrome.ReleaseHeaderMenu(header);
        released.IndexOf("</details>", StringComparison.Ordinal).ShouldBeLessThan(released.IndexOf("<nav", StringComparison.Ordinal));
        released.ShouldContain("</details><nav class=\"cms-nav\">");
        CmsPublicChrome.ReleaseHeaderMenu(released).ShouldBe(released);
    }

    [Fact]
    public void Resolver_classifies_pages_posts_listings_redirects_and_delegates()
    {
        var home = Plan("/");
        home.Kind.ShouldBe(CmsDeliveryResolutionKind.Page);
        home.Slug.ShouldBe(CMSConsts.HomeSlug);
        home.Culture.ShouldBe("en");

        var page = Plan("/fa/p/about");
        page.Kind.ShouldBe(CmsDeliveryResolutionKind.Page);
        page.Culture.ShouldBe("fa");
        page.Slug.ShouldBe("about");

        Plan("/blog/hello").Kind.ShouldBe(CmsDeliveryResolutionKind.Post);
        Plan("/blog").Kind.ShouldBe(CmsDeliveryResolutionKind.BlogArchive);
        Plan("/category/news").Kind.ShouldBe(CmsDeliveryResolutionKind.Category);
        Plan("/category/news").Slug.ShouldBe("news");
        Plan("/search").Kind.ShouldBe(CmsDeliveryResolutionKind.Search);

        var knowledgeBase = Plan("/kb/article");
        knowledgeBase.Kind.ShouldBe(CmsDeliveryResolutionKind.NotCms);
        knowledgeBase.Delegate.ShouldBe(CmsDeliveryDelegates.KnowledgeBase);
        knowledgeBase.StatusCode.ShouldBe(404);

        Plan("/panel").Delegate.ShouldBe(CmsDeliveryDelegates.Console);
        Plan("/account/login").Delegate.ShouldBe(CmsDeliveryDelegates.Console);
        Plan("/connect/authorize").Delegate.ShouldBe(CmsDeliveryDelegates.Console);
        var share = Plan("/cms/share/token");
        share.Kind.ShouldBe(CmsDeliveryResolutionKind.Page);
        share.IsSharePreview.ShouldBeTrue();
        share.Slug.ShouldBe("token");
        share.Delegate.ShouldBeNull();
        share.IsTerminal.ShouldBeFalse();
        CmsPublicPath.IsSharePreview("/cms/share/token").ShouldBeTrue();
        CmsPublicPath.IsSharePreview("/p/about").ShouldBeFalse();
        var preview = Plan("/cms/preview/11111111-1111-1111-1111-111111111111");
        preview.Kind.ShouldBe(CmsDeliveryResolutionKind.NotCms);
        preview.Delegate.ShouldBeNull();
        preview.StatusCode.ShouldBe(404);
        Plan("/cms/preview/11111111-1111-1111-1111-111111111111?culture=en").Path
            .ShouldBe("/cms/preview/11111111-1111-1111-1111-111111111111");
        Plan("/api/cms").Delegate.ShouldBeNull();
        Plan("/api/cms").Kind.ShouldBe(CmsDeliveryResolutionKind.NotCms);

        var unknownCulture = Plan("/zz/p/about");
        unknownCulture.Kind.ShouldBe(CmsDeliveryResolutionKind.NotFound);
        unknownCulture.StatusCode.ShouldBe(404);
        unknownCulture.Delegate.ShouldBeNull();

        var stageCultures = new[] { "en" };
        var faAbout = CmsDeliveryResolver.Plan("/fa/p/about", null, "en", stageCultures);
        faAbout.Kind.ShouldBe(CmsDeliveryResolutionKind.Page);
        faAbout.Culture.ShouldBe("fa");
        faAbout.Slug.ShouldBe("about");
        faAbout.StatusCode.ShouldBe(200);
        faAbout.CultureMissingFromSite.ShouldBeTrue();
        var arAbout = CmsDeliveryResolver.Plan("/ar/p/about", null, "fa", stageCultures);
        arAbout.Kind.ShouldBe(CmsDeliveryResolutionKind.Page);
        arAbout.Culture.ShouldBe("ar");
        arAbout.CultureMissingFromSite.ShouldBeTrue();
        CmsDeliveryResolver.Plan("/en/p/about", null, "fa", stageCultures).CultureMissingFromSite.ShouldBeFalse();
        CmsDeliveryResolver.Plan("/zz/p/about", null, "en", stageCultures).Kind.ShouldBe(CmsDeliveryResolutionKind.NotFound);
        var unknownPublic = Plan("/en/qa-no-such-page");
        unknownPublic.Kind.ShouldBe(CmsDeliveryResolutionKind.NotFound);
        unknownPublic.StatusCode.ShouldBe(404);
        unknownPublic.Culture.ShouldBe("en");
        unknownPublic.IsTerminal.ShouldBeTrue();
        unknownPublic.Delegate.ShouldBeNull();
        Plan("/fa/blog").Kind.ShouldBe(CmsDeliveryResolutionKind.BlogArchive);
        Plan("/api/cms").Kind.ShouldBe(CmsDeliveryResolutionKind.NotCms);

        var missing = Complete(Plan("/p/missing"), content: null);
        missing.Kind.ShouldBe(CmsDeliveryResolutionKind.NotFound);
        missing.StatusCode.ShouldBe(404);

        var published = Complete(Plan("/p/about"), new CmsPublishedPageDto { Kind = PageKind.Page, Culture = "en", Slug = "about" });
        published.Kind.ShouldBe(CmsDeliveryResolutionKind.Page);
        published.StatusCode.ShouldBe(200);
        published.UsesHostTenant.ShouldBeTrue();

        var post = Complete(Plan("/blog/hello"), new CmsPublishedPageDto { Kind = PageKind.Post, Culture = "en" });
        post.Kind.ShouldBe(CmsDeliveryResolutionKind.Post);

        var archive = Complete(Plan("/blog"), content: null);
        archive.Kind.ShouldBe(CmsDeliveryResolutionKind.BlogArchive);
        archive.StatusCode.ShouldBe(200);
        archive.IsBuiltIn.ShouldBeTrue();

        var category = Complete(Plan("/category/news"), content: null);
        category.Kind.ShouldBe(CmsDeliveryResolutionKind.Category);
        category.IsBuiltIn.ShouldBeTrue();

        var search = Complete(Plan("/search"), content: null);
        search.Kind.ShouldBe(CmsDeliveryResolutionKind.Search);
        search.StatusCode.ShouldBe(200);
        var indexedSearch = Complete(Plan("/fa/search"), new CmsPublishedPageDto { Kind = PageKind.Page, Slug = "search", NoIndex = false });
        indexedSearch.Page.ShouldNotBeNull();
        indexedSearch.Page.NoIndex.ShouldBeTrue();

        var permanent = Complete(Plan("/old"), redirect: new PublicRedirectRuleDto
        {
            FromPath = "/old",
            ToPath = "/new",
            Type = RedirectType.Permanent
        });
        permanent.Kind.ShouldBe(CmsDeliveryResolutionKind.Redirect);
        permanent.StatusCode.ShouldBe(301);

        var gone = Complete(Plan("/retired"), redirect: new PublicRedirectRuleDto
        {
            FromPath = "/retired",
            ToPath = "",
            Type = RedirectType.Gone
        });
        gone.Kind.ShouldBe(CmsDeliveryResolutionKind.Gone);
        gone.StatusCode.ShouldBe(410);

        var knowledgeBaseRedirect = Complete(Plan("/kb"), redirect: new PublicRedirectRuleDto
        {
            FromPath = "/kb",
            ToPath = "/help",
            Type = RedirectType.Permanent
        });
        knowledgeBaseRedirect.Kind.ShouldBe(CmsDeliveryResolutionKind.Redirect);
        knowledgeBaseRedirect.Delegate.ShouldBeNull();

        var apiRedirect = Complete(Plan("/api/secret"), redirect: new PublicRedirectRuleDto
        {
            FromPath = "/api/secret",
            ToPath = "/elsewhere",
            Type = RedirectType.Permanent
        });
        apiRedirect.Kind.ShouldBe(CmsDeliveryResolutionKind.NotCms);
        apiRedirect.Redirect.ShouldBeNull();

        CmsDeliveryResolver.AllowsRedirect("/kb").ShouldBeTrue();
        CmsDeliveryResolver.AllowsRedirect("/api/cms").ShouldBeFalse();
        CmsDeliveryResolver.AllowsRedirect("/robots.txt").ShouldBeFalse();
    }

    [Fact]
    public void Host_list_normalizes_and_an_empty_list_matches_the_host_tenant()
    {
        CmsPublicHosts.Normalize("https://WWW.Example.com:443/path").ShouldBe("www.example.com");
        CmsPublicHosts.Normalize("  ").ShouldBeNull();
        CmsPublicHosts.Matches("other.example", Array.Empty<string>()).ShouldBeTrue();
        CmsPublicHosts.Matches(null, new[] { "www.example.com" }).ShouldBeTrue();
        CmsPublicHosts.Matches("WWW.Example.com", new[] { "www.example.com" }).ShouldBeTrue();
        CmsPublicHosts.Matches("other.example", new[] { "www.example.com" }).ShouldBeFalse();

        var settings = new SiteSettings(Guid.NewGuid(), "en");
        settings.SetPublicHosts(new[] { "https://WWW.Example.com/docs", "www.example.com", " " });
        settings.GetPublicHosts().ShouldBe(new[] { "www.example.com" });
        settings.SetPublicHosts(null);
        settings.GetPublicHosts().ShouldBeEmpty();

        var matched = Complete(Plan("/"), new CmsPublishedPageDto { Kind = PageKind.Page }, host: "www.example.com", hosts: new[] { "www.example.com" });
        matched.PublicHostMatched.ShouldBeTrue();
        matched.UsesHostTenant.ShouldBeTrue();
        matched.RequestedHost.ShouldBe("www.example.com");

        var missed = Complete(Plan("/"), new CmsPublishedPageDto { Kind = PageKind.Page }, host: "other.example", hosts: new[] { "www.example.com" });
        missed.PublicHostMatched.ShouldBeFalse();
        missed.Kind.ShouldBe(CmsDeliveryResolutionKind.Page);
        missed.UsesHostTenant.ShouldBeTrue();
    }

    [Fact]
    public void Gone_redirects_allow_an_empty_target_and_other_types_do_not()
    {
        var gone = new RedirectRule(Guid.NewGuid(), "/retired", "", RedirectType.Gone);
        gone.Type.ShouldBe(RedirectType.Gone);
        gone.ToPath.ShouldBe(string.Empty);
        ((int)RedirectType.Gone).ShouldBe(410);

        var permanent = new RedirectRule(Guid.NewGuid(), "/old", "/new", RedirectType.Permanent);
        permanent.ToPath.ShouldBe("/new");
        Should.Throw<Exception>(() => new RedirectRule(Guid.NewGuid(), "/old", " ", RedirectType.Found));
    }

    [Fact]
    public void Robots_disallow_every_environment_except_production()
    {
        var production = CmsDeliveryRobots.Build("User-agent: *\nAllow: /\n", "Production", "https://WWW.Example.com");
        production.NoIndex.ShouldBeFalse();
        production.Body.ShouldContain("Allow: /");
        production.Host.ShouldBe("www.example.com");
        production.Environment.ShouldBe("Production");

        var staging = CmsDeliveryRobots.Build("User-agent: *\nAllow: /\n", "Staging", "www.example.com");
        staging.NoIndex.ShouldBeTrue();
        staging.Body.ShouldBe(CmsDeliveryRobots.DisallowAll);
        staging.Environment.ShouldBe("Staging");

        CmsDeliveryRobots.Build(null, null, null).Body.ShouldContain("Allow: /");
    }

    [Fact]
    public void Sitemap_adds_x_default_only_when_several_cultures_exist()
    {
        var alternates = CmsSitemapAlternates.WithXDefault(
            new List<SitemapAlternateDto>
            {
                new() { Culture = "en", Location = "/" },
                new() { Culture = "fa", Location = "/fa" }
            },
            "en");
        alternates.Count.ShouldBe(3);
        alternates.Single(item => item.Culture == CmsSitemapAlternates.XDefault).Location.ShouldBe("/");

        CmsSitemapAlternates.WithXDefault(
            new List<SitemapAlternateDto> { new() { Culture = "en", Location = "/" } },
            "en").Count.ShouldBe(1);

        typeof(SitemapUrlDto).GetProperty(nameof(SitemapUrlDto.Location)).ShouldNotBeNull();
        typeof(SitemapUrlDto).GetProperty(nameof(SitemapUrlDto.NoIndex)).ShouldNotBeNull();
        typeof(SitemapUrlDto).GetProperty(nameof(SitemapUrlDto.ExpiresAt)).ShouldNotBeNull();
        typeof(CmsPublishedPageDto).GetProperty(nameof(CmsPublishedPageDto.ExpiresAt)).ShouldNotBeNull();
    }

    [Fact]
    public void Read_scope_denies_only_client_tokens_that_lack_it()
    {
        new SufiCMSDeliveryOptions().RequireReadScopeForClientTokens.ShouldBeFalse();
        CmsDeliveryConsts.ReadScope.ShouldBe(CMSPermissions.Delivery.Read);
        CmsDeliveryConsts.ReadScope.ShouldBe("SufiCMS.Delivery.Read");
        CMSPermissions.Delivery.Read.StartsWith(CMSPermissions.Pages.Default, StringComparison.Ordinal).ShouldBeFalse();
        CMSPermissions.Delivery.Read.StartsWith(CMSPermissions.Seo.Default, StringComparison.Ordinal).ShouldBeFalse();
        CMSPermissions.Delivery.Read.StartsWith(CMSPermissions.Webhooks.Default, StringComparison.Ordinal).ShouldBeFalse();
        CMSPermissions.GetAll().Count(permission => permission == CMSPermissions.Delivery.Read).ShouldBe(1);

        CMSPermissions.IsReadOnlyDeliveryGrant(new[] { CMSPermissions.Delivery.Read }).ShouldBeTrue();
        CMSPermissions.IsReadOnlyDeliveryGrant(new[] { CMSPermissions.Delivery.Read, "Other.Product" }).ShouldBeTrue();
        CMSPermissions.IsReadOnlyDeliveryGrant(new[] { CMSPermissions.Delivery.Read, CMSPermissions.Pages.Edit }).ShouldBeFalse();
        CMSPermissions.IsReadOnlyDeliveryGrant(new[] { CMSPermissions.Pages.Default }).ShouldBeFalse();
        CMSPermissions.IsReadOnlyDeliveryGrant(null).ShouldBeFalse();

        CmsDeliveryAccess.DenyClient(false, false, null).ShouldBeFalse();
        CmsDeliveryAccess.DenyClient(true, true, null).ShouldBeFalse();
        CmsDeliveryAccess.DenyClient(true, false, new[] { CmsDeliveryConsts.ReadScope }).ShouldBeFalse();
        CmsDeliveryAccess.DenyClient(true, false, new[] { CmsDeliveryConsts.PreviewScope }).ShouldBeFalse();
        CmsDeliveryAccess.DenyClient(true, false, new[] { "SufiPlatform" }).ShouldBeTrue();

        var scopes = CmsDeliveryAccess.ReadScopes(new[]
        {
            new Claim("scope", CmsDeliveryConsts.ReadScope + " SufiPlatform"),
            new Claim("oi_scp", CmsDeliveryConsts.PreviewScope)
        });
        scopes.ShouldContain(CmsDeliveryConsts.ReadScope);
        scopes.ShouldContain(CmsDeliveryConsts.PreviewScope);
    }

    [Fact]
    public void Delivery_routes_stamp_header_and_purge_events_match_the_contract()
    {
        var route = typeof(CmsDeliveryController).GetCustomAttribute<RouteAttribute>();
        route.ShouldNotBeNull();
        route.Template.ShouldBe(CmsDeliveryConsts.RoutePrefix);
        CmsDeliveryConsts.StampHeader.ShouldBe("X-SufiCMS-Stamp");

        Template(nameof(CmsDeliveryController.ResolveAsync)).ShouldBe("resolve");
        Template(nameof(CmsDeliveryController.GetBundleAsync)).ShouldBe("bundle");
        Template(nameof(CmsDeliveryController.GetDeliveryStampAsync)).ShouldBe("stamp");
        Template(nameof(CmsDeliveryController.GetRobotsAsync)).ShouldBe("robots");
        Template(nameof(CmsDeliveryController.GetDeliverySitemapAsync)).ShouldBe("sitemap");
        Template(nameof(CmsDeliveryController.GetBlogAsync)).ShouldBe("blog");
        Template(nameof(CmsDeliveryController.GetCategoryAsync)).ShouldBe("categories/{name}");

        var posts = typeof(CmsDeliveryController).GetMethod(nameof(CmsDeliveryController.GetPostsAsync));
        posts.ShouldNotBeNull();
        posts.GetParameters().Any(parameter => parameter.Name == "category").ShouldBeTrue();

        typeof(ICmsDeliveryAppService).GetMethod(nameof(ICmsDeliveryAppService.ResolveAsync)).ShouldNotBeNull();
        typeof(ICmsDeliveryAppService).GetMethod(nameof(ICmsDeliveryAppService.GetBundleAsync)).ShouldNotBeNull();
        typeof(ICmsDeliveryAppService).GetMethod(nameof(ICmsDeliveryAppService.GetStampAsync)).ShouldNotBeNull();
        typeof(ICmsDeliveryAppService).GetMethod(nameof(ICmsDeliveryAppService.GetRobotsAsync)).ShouldNotBeNull();
        typeof(ICmsDeliveryAppService).GetMethod(nameof(ICmsDeliveryAppService.GetSitemapAsync)).ShouldNotBeNull();

        CmsWebhookEvents.All.ShouldBe(new[] { "page.published", "page.unpublished", "page.deleted" });
        CmsListingScope.Select("news", "guides").ShouldBe(("guides", true));
        CmsListingScope.Select("news", null).ShouldBe(("news", false));
    }

    private static string? Template(string methodName)
    {
        var method = typeof(CmsDeliveryController).GetMethod(methodName);
        method.ShouldNotBeNull();
        return method.GetCustomAttribute<HttpGetAttribute>()?.Template;
    }

    private static CmsDeliveryRoutePlan Plan(string path, string? culture = null) =>
        CmsDeliveryResolver.Plan(path, culture, "en", Cultures);

    private static CmsDeliveryResolutionDto Complete(
        CmsDeliveryRoutePlan plan,
        CmsPublishedPageDto? content = null,
        PublicRedirectRuleDto? redirect = null,
        string? host = null,
        IReadOnlyList<string>? hosts = null) =>
        CmsDeliveryResolver.Complete(plan, new CmsDeliveryResolveFacts
        {
            Host = host,
            PublicHosts = hosts ?? Array.Empty<string>(),
            Content = content,
            Redirect = redirect
        });
}
