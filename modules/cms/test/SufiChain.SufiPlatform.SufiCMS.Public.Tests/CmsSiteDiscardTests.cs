using System;
using System.Threading.Tasks;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsSiteDiscardTests
{
    [Fact]
    public void DiscardAssetsDraft_RestoresPublished_RecordsRevisionOfDiscarded()
    {
        var settings = PublishedSite("published-css", "published-js");
        settings.SetDraftAssets("draft-css", "draft-js");

        var (css, js) = SiteAssetDiscard.Apply(settings);

        css.ShouldBe("draft-css");
        js.ShouldBe("draft-js");
        settings.DraftCss.ShouldBe("published-css");
        settings.DraftJs.ShouldBe("published-js");
    }

    [Fact]
    public void DiscardAssetsDraft_ScriptChange_RequiresEditScripts()
    {
        var unchanged = PublishedSite("css", "same");
        unchanged.SetDraftAssets("css-only", "same");
        SiteAssetDiscard.RequiresEditScripts(unchanged).ShouldBeFalse();

        var changed = PublishedSite("css", "published-js");
        changed.SetDraftAssets("css", "draft-js");
        SiteAssetDiscard.RequiresEditScripts(changed).ShouldBeTrue();
    }

    [Fact]
    public void Revisions_SiteWithoutRevisions_GetsBaseline()
    {
        SiteRevisionBaseline.ShouldRecord(0).ShouldBeTrue();
        SiteRevisionBaseline.ShouldRecord(1).ShouldBeFalse();
    }

    [Fact]
    public async Task SiteCode_Discard_AsksConfirmAndReloadsEditors()
    {
        var session = new CmsSiteCodeSession();
        session.OnEditorDirty(css: true, dirty: true);
        var discarded = false;

        var stayed = await session.DiscardAsync(
            () => Task.FromResult(false),
            () =>
            {
                discarded = true;
                return Task.FromResult(("published", "published-js"));
            });

        stayed.ShouldBeFalse();
        discarded.ShouldBeFalse();
        session.CssDirty.ShouldBeTrue();

        var reloaded = await session.DiscardAsync(
            () => Task.FromResult(true),
            () => Task.FromResult(("published-css", "published-js")));

        reloaded.ShouldBeTrue();
        session.LastCss.ShouldBe("published-css");
        session.LastJs.ShouldBe("published-js");
        session.CssDirty.ShouldBeFalse();
        session.SaveEnabled.ShouldBeFalse();
    }

    private static SiteSettings PublishedSite(string css, string js)
    {
        var settings = new SiteSettings(Guid.NewGuid(), "en");
        settings.SetDraftAssets(css, js);
        settings.PublishAssets("hash", DateTime.UtcNow);
        return settings;
    }
}
