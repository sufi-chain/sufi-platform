using Shouldly;
using SufiChain.SufiPlatform.SufiCMS;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsOptionalPageLinkTests
{
    [Fact]
    public void About_and_contact_links_stay_only_when_those_pages_are_published()
    {
        const string html =
            "<ul class=\"cms-footer-pages\">" +
            "<li><a href=\"/fa/p/about\">درباره</a></li>" +
            "<li><a href=\"/fa/p/contact\">تماس</a></li>" +
            "<li><a href=\"/blog\">وبلاگ</a></li>" +
            "</ul>";

        CmsPublicMenuLinks.OptionalPageSlug("/fa/p/about").ShouldBe("about");
        CmsPublicMenuLinks.OptionalPageSlug("/p/contact").ShouldBe("contact");
        CmsPublicMenuLinks.OptionalPageSlug("/blog").ShouldBeNull();

        var kept = CmsPublicMenuLinks.OmitUnpublishedPageLinks(html, ["about"]);
        kept.ShouldContain("/fa/p/about");
        kept.ShouldNotContain("/fa/p/contact");
        kept.ShouldContain("/blog");

        CmsPublicMenuLinks.OmitUnpublishedPageLinks(html, ["about", "contact"]).ShouldBe(html);
    }

    [Fact]
    public void Contact_seed_is_localized_for_fa()
    {
        CmsSeedResources.Read("contact.html", "fa").ShouldContain("تماس با ما");
        CmsSeedResources.Read("contact.html", "en").ShouldContain("Contact us");
    }
}
