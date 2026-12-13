using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsPreviewUrlTests
{
    private static readonly Guid PageId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void All_in_one_preview_stays_on_cms_preview()
    {
        CmsUrls.Preview(PageId, "en", edit: true).ShouldBe(
            "/cms/preview/11111111-1111-1111-1111-111111111111?culture=en&edit=1");
        CmsUrls.Preview(PageId, null, edit: false, panelHost: false).ShouldBe(
            "/cms/preview/11111111-1111-1111-1111-111111111111");
    }

    [Fact]
    public void Panel_host_preview_uses_panel_cms_preview()
    {
        CmsUrls.Preview(PageId, "en", edit: true, panelHost: true).ShouldBe(
            "/panel/cms/preview/11111111-1111-1111-1111-111111111111?culture=en&edit=1");
        CmsUrls.IsPanelContext("/panel/admin/cms/content/" + PageId).ShouldBeTrue();
        CmsUrls.IsPanelContext("/cms/preview/" + PageId).ShouldBeFalse();
        CmsUrls.IsPanelContext("https://console.sufichain.com/panel/dashboard").ShouldBeTrue();
    }

    [Fact]
    public void Route_matcher_accepts_panel_and_public_preview_paths()
    {
        CMSRouteMatcher.TryMatch("/cms/preview/" + PageId, out var publicRoute).ShouldBeTrue();
        publicRoute.Kind.ShouldBe(CmsRouteKind.Preview);
        publicRoute.Slug.ShouldBe(PageId.ToString("D"));

        CMSRouteMatcher.TryMatch("/panel/cms/preview/" + PageId, out var panelRoute).ShouldBeTrue();
        panelRoute.Kind.ShouldBe(CmsRouteKind.Preview);
        panelRoute.Slug.ShouldBe(PageId.ToString("D"));

        CMSRouteMatcher.TryMatch("/panel/cms/preview/not-a-guid", out _).ShouldBeFalse();
    }
}
