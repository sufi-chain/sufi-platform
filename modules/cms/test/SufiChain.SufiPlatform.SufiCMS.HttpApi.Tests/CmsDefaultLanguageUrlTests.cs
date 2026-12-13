using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsDefaultLanguageUrlTests
{
    private static readonly string[] Cultures = ["en", "fa", "ar", "es"];

    [Fact]
    public void Unprefixed_routes_use_the_site_default_culture()
    {
        CmsDeliveryResolver.Plan("/", "fa", "en", Cultures).Culture.ShouldBe("en");
        CmsDeliveryResolver.Plan("/blog", "fa", "en", Cultures).Culture.ShouldBe("en");
        CmsDeliveryResolver.Plan("/p/cms", "fa", "en", Cultures).Culture.ShouldBe("en");
        CmsDeliveryResolver.Plan("/", "en", "fa", Cultures).Culture.ShouldBe("fa");
        CmsDeliveryResolver.Plan("/en", "fa", "fa", Cultures).Culture.ShouldBe("en");
        CmsDeliveryResolver.Plan("/en/p/cms", "fa", "en", Cultures).Culture.ShouldBe("en");
        CmsDeliveryResolver.Plan("/fa/blog", "en", "en", Cultures).Culture.ShouldBe("fa");
        CmsDeliveryResolver.Plan("/fa/p/cms", "en", "en", Cultures).Culture.ShouldBe("fa");
    }

    [Fact]
    public void Blog_index_canonical_is_the_blog_path_not_a_page_path()
    {
        CmsUrls.Page(PageKind.Page, CMSConsts.BlogSlug, "en", "en").ShouldBe("/blog");
        CmsUrls.Page(PageKind.Page, CMSConsts.BlogSlug, "fa", "en").ShouldBe("/fa/blog");
        CmsUrls.Page(PageKind.Page, CMSConsts.BlogSlug, "en", "fa").ShouldBe("/en/blog");
        CmsUrls.Page(PageKind.Page, "about", "en", "en").ShouldBe("/p/about");
        CmsUrls.SwitchLink("/", "en", "en").ShouldBe("/en");
    }

    [Fact]
    public void Blog_index_sitemap_uses_the_default_culture_as_x_default()
    {
        var urls = CmsBlogIndexSitemap.Create("en", Cultures);

        urls.Select(url => url.Location).ShouldBe(new[] { "/blog", "/fa/blog", "/ar/blog", "/es/blog" });
        urls.ShouldAllBe(url => url.Alternates.Any(alternate =>
            alternate.Culture == "x-default" && alternate.Location == "/blog"));
        urls.Single(url => url.Culture == "fa").Alternates
            .ShouldContain(alternate => alternate.Culture == "fa" && alternate.Location == "/fa/blog");
    }

    [Fact]
    public void Generic_blog_titles_take_the_localized_default_without_replacing_editor_copy()
    {
        CmsBlogIndex.IsGenericTitle("Blog").ShouldBeTrue();
        CmsBlogIndex.IsGenericTitle("وبلاگ").ShouldBeTrue();
        CmsBlogIndex.IsGenericTitle("المدونة").ShouldBeTrue();
        CmsBlogIndex.IsGenericTitle("Notes and announcements").ShouldBeFalse();
        CmsBlogIndex.UseDefaultTitle("Blog", null).ShouldBeTrue();
        CmsBlogIndex.UseDefaultTitle("Blog", "Blog").ShouldBeFalse();

        var generic = PublishedBlog("Blog");
        generic.ApplyBlogIndexDefaults("Notes and announcements", "Notes, announcements, and longer reads from the site.").ShouldBeTrue();
        generic.PublishedTitle.ShouldBe("Notes and announcements");
        generic.PublishedMetaTitle.ShouldBe("Notes and announcements");
        generic.PublishedMetaDescription.ShouldBe("Notes, announcements, and longer reads from the site.");
        generic.PublishedHtml.ShouldBe(string.Empty);

        var custom = PublishedBlog("Journal");
        custom.SetSeo("Journal", "Custom copy", null, "https://example.com/journal", false);
        custom.PublishMetadata();
        custom.ApplyBlogIndexDefaults("Notes and announcements", "Notes, announcements, and longer reads from the site.").ShouldBeFalse();
        custom.PublishedTitle.ShouldBe("Journal");
        custom.PublishedMetaDescription.ShouldBe("Custom copy");
        custom.PublishedCanonicalUrl.ShouldBe("https://example.com/journal");
    }

    private static PageVariant PublishedBlog(string title)
    {
        var page = new Page(Guid.NewGuid(), PageKind.Page, CMSConsts.BlogSlug, "en");
        var variant = page.AddVariant(Guid.NewGuid(), "en", title);
        page.Publish(DateTime.UtcNow, _ => "hash", "en");
        return variant;
    }
}
