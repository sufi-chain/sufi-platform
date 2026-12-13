using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using SufiChain.SufiPlatform.SufiCMS.Html;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsPostEditorSaveTests
{
    [Fact]
    public void CodeSave_CancelsPendingRichAutosave()
    {
        var coordinator = new CmsPostSaveCoordinator();
        var scheduled = coordinator.Epoch;
        coordinator.ShouldScheduleAutosave("<p>typed</p>", "<p>saved</p>", readOnly: false).ShouldBeTrue();
        coordinator.ShouldRun(scheduled).ShouldBeTrue();

        coordinator.CancelPendingRichAutosave();

        coordinator.ShouldRun(scheduled).ShouldBeFalse();
    }

    [Fact]
    public void SetDocumentEcho_DoesNotAutosave()
    {
        var coordinator = new CmsPostSaveCoordinator();
        coordinator.ExpectSetDocumentEcho();

        coordinator.ShouldScheduleAutosave("<p>reserialized and shorter</p>", "<p>saved <strong>body</strong></p>", readOnly: false)
            .ShouldBeFalse();
        coordinator.ShouldScheduleAutosave("<p>a real edit</p>", "<p>saved <strong>body</strong></p>", readOnly: false)
            .ShouldBeTrue();
    }

    [Fact]
    public async Task CreateAndEdit_Success_ClosesAndNavigates_Once()
    {
        var session = new CmsCreateAndEditSession();
        var id = Guid.NewGuid();
        var creates = 0;

        await session.CompleteAsync(() =>
        {
            creates++;
            return Task.FromResult(id);
        }, _ => Task.CompletedTask);
        await session.CompleteAsync(() =>
        {
            creates++;
            return Task.FromResult(Guid.NewGuid());
        }, _ => Task.CompletedTask);

        creates.ShouldBe(1);
        session.CreateCount.ShouldBe(1);
        session.DialogOpen.ShouldBeFalse();
        session.NavigatedTo.ShouldBe(id);
        session.OpenError.ShouldBeNull();
    }

    [Fact]
    public async Task CreateAndEdit_RetryAfterError_DoesNotCreateSecondPost()
    {
        var session = new CmsCreateAndEditSession();
        var id = Guid.NewGuid();
        var creates = 0;

        await session.CompleteAsync(
            () =>
            {
                creates++;
                return Task.FromResult(id);
            },
            _ => throw new InvalidOperationException("editor failed"));

        session.DialogOpen.ShouldBeFalse();
        session.OpenError.ShouldNotBeNull();
        session.CreatedId.ShouldBe(id);

        await session.CompleteAsync(
            () =>
            {
                creates++;
                return Task.FromResult(Guid.NewGuid());
            },
            _ => Task.CompletedTask);

        creates.ShouldBe(1);
        session.NavigatedTo.ShouldBe(id);
        session.OpenError.ShouldBeNull();
    }
}

public class CmsHtmlAnnotatorRoundTripTests
{
    private readonly CmsHtmlAnnotator _annotator = new();

    [Theory]
    [InlineData("<p>a <strong>b</strong> <a href=\"/x\">c</a></p>", "a b c")]
    [InlineData("<ul><li><a href=\"/x\"><strong>d</strong></a> e</li></ul>", "d e")]
    [InlineData("<p>متن <strong>پررنگ</strong> و <a href=\"/x\">پیوند</a></p>", "متن پررنگ و پیوند")]
    public void Annotate_KeepsInlineText_AndIsStable(string html, string visibleText)
    {
        var once = _annotator.Annotate(html);
        var twice = _annotator.Annotate(once);

        twice.ShouldBe(once);
        once.ShouldNotContain("li&gt;");
        VisibleText(once).ShouldBe(visibleText);
        once.ShouldContain("href=\"/x\"");
    }

    [Fact]
    public void Save_Twice_NoLoss()
    {
        const string html = "<p>a <strong>b</strong> <a href=\"/x\">c</a></p>";
        var saved = _annotator.Annotate(html);
        var reloaded = _annotator.Annotate(saved);
        var savedAgain = _annotator.Annotate(reloaded);

        savedAgain.ShouldBe(saved);
        VisibleText(savedAgain).ShouldBe("a b c");
    }

    [Fact]
    public void LongPost_SurvivesOneChunkBoundary()
    {
        var body = new string('م', 9000);
        var html = $"<p>{body} <strong>پررنگ</strong> <a href=\"/x\">پیوند</a></p>";

        var once = _annotator.Annotate(html);
        var twice = _annotator.Annotate(once);

        twice.ShouldBe(once);
        once.Length.ShouldBeGreaterThan(8000);
        VisibleText(once).ShouldContain(body);
        VisibleText(once).ShouldContain("پررنگ");
        VisibleText(once).ShouldContain("پیوند");
        once.ShouldNotContain("li&gt;");
    }

    private static string VisibleText(string html)
    {
        var document = CmsHtml.Parse(html);
        return string.Join(' ', (document.Body?.TextContent ?? string.Empty)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
