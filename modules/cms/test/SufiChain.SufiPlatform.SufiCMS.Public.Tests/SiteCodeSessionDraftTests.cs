using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class SiteCodeSessionDraftTests
{
    [Fact]
    public void SiteCode_UnsavedTextRestoredAfterReload()
    {
        var siteId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var tenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");

        var hostKey = SiteCodeSessionDraft.StorageKey(null, siteId);
        var tenantKey = SiteCodeSessionDraft.StorageKey(tenantId, siteId);
        hostKey.ShouldNotBe(tenantKey);
        hostKey.ShouldContain("host");
        tenantKey.ShouldContain(tenantId.ToString("N"));

        var draft = SiteCodeSessionDraft.TryParse(
            SiteCodeSessionDraft.Serialize("body{color:red}", "console.log(1)"));

        SiteCodeSessionDraft.ShouldOfferRestore(draft, "body{}", string.Empty).ShouldBeTrue();
        draft!.Css.ShouldBe("body{color:red}");
        draft.Js.ShouldBe("console.log(1)");
    }

    [Fact]
    public void SiteCode_SavedText_DoesNotOfferRestore_AndBadJsonIsIgnored()
    {
        var saved = SiteCodeSessionDraft.TryParse(SiteCodeSessionDraft.Serialize("a{}", "b"));
        SiteCodeSessionDraft.ShouldOfferRestore(saved, "a{}", "b").ShouldBeFalse();
        SiteCodeSessionDraft.ShouldOfferRestore(null, "a{}", "b").ShouldBeFalse();
        SiteCodeSessionDraft.TryParse("not-json").ShouldBeNull();
        SiteCodeSessionDraft.TryParse(null).ShouldBeNull();
    }
}
