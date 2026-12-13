using System;
using System.Threading.Tasks;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsSiteCodeSaveTests
{
    [Fact]
    public void SiteCode_EditorDirty_EnablesSaveDraft()
    {
        var session = new CmsSiteCodeSession();
        session.SaveEnabled.ShouldBeFalse();

        session.OnEditorDirty(css: true, dirty: true);

        session.SaveEnabled.ShouldBeTrue();
        session.CssDirty.ShouldBeTrue();
    }

    [Fact]
    public async Task SiteCode_Save_ReadsEditorsThenCallsUpdateAssets()
    {
        var session = new CmsSiteCodeSession();
        session.OnEditorDirty(css: true, dirty: true);
        var css = "body{color:red}";
        var js = "console.log(1)";
        var updated = false;

        var saved = await session.SaveAsync(
            () => Task.FromResult(css),
            () => Task.FromResult(js),
            (readCss, readJs) =>
            {
                readCss.ShouldBe(css);
                readJs.ShouldBe(js);
                updated = true;
                return Task.CompletedTask;
            });

        saved.ShouldBeTrue();
        updated.ShouldBeTrue();
        session.SaveEnabled.ShouldBeFalse();
        session.RevisionRecorded.ShouldBeTrue();
    }

    [Fact]
    public async Task SiteCode_ReadFailure_ShowsErrorAndKeepsSaveEnabled()
    {
        var session = new CmsSiteCodeSession();
        session.OnEditorDirty(css: true, dirty: true);
        var updated = false;

        var saved = await session.SaveAsync(
            () => throw new InvalidOperationException("chunk"),
            () => Task.FromResult("ok"),
            (_, _) =>
            {
                updated = true;
                return Task.CompletedTask;
            });

        saved.ShouldBeFalse();
        updated.ShouldBeFalse();
        session.SaveEnabled.ShouldBeTrue();
        session.ReadErrorKey.ShouldBe(CmsSiteCodeSession.ReadFailedKey);
    }

    [Fact]
    public async Task UpdateAssets_141KbCss_SavesAndRecordsRevision()
    {
        var css = new string('a', 141 * 1024);
        var js = "window.site = true;";
        var settings = new SiteSettings(Guid.NewGuid(), "en");
        settings.SetDraftAssets(css, js);

        settings.DraftCss.ShouldBe(css);
        settings.DraftJs.ShouldBe(js);

        var session = new CmsSiteCodeSession();
        session.OnEditorDirty(css: true, dirty: true);
        var saved = await session.SaveAsync(
            () => Task.FromResult(settings.DraftCss!),
            () => Task.FromResult(settings.DraftJs!),
            (readCss, readJs) =>
            {
                readCss.Length.ShouldBe(141 * 1024);
                readJs.ShouldBe(js);
                return Task.CompletedTask;
            });

        saved.ShouldBeTrue();
        session.LastCss.ShouldBe(css);
        session.RevisionRecorded.ShouldBeTrue();
    }
}
