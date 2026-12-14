using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsCodeDraftBufferTests
{
    [Fact]
    public void Closed_dialog_does_not_mount_or_save_the_draft()
    {
        var buffer = new CmsCodeDraftBuffer();

        buffer.Apply(open: false, "<section>سلام</section>", "body{}", "console.log(1)");

        buffer.MountEditors.ShouldBeFalse();
        buffer.TryCreateSave(canEditScripts: true, "console.log(1)", out _).ShouldBeFalse();
    }

    [Fact]
    public void Opening_loads_the_current_draft_and_ignores_an_empty_echo()
    {
        var buffer = new CmsCodeDraftBuffer();

        buffer.Apply(open: true, "<section>سلام</section>", "body{}", "var n = 1;");

        buffer.MountEditors.ShouldBeTrue();
        buffer.Html.ShouldBe("<section>سلام</section>");
        buffer.Css.ShouldBe("body{}");
        buffer.Js.ShouldBe("var n = 1;");
        buffer.TryAcceptHtml(string.Empty).ShouldBeFalse();
        buffer.Html.ShouldBe("<section>سلام</section>");
        buffer.IsDirty.ShouldBeFalse();

        buffer.TryCreateSave(canEditScripts: true, "var n = 1;", out var saved).ShouldBeTrue();
        saved.Html.ShouldBe("<section>سلام</section>");
        saved.Css.ShouldBe("body{}");
        saved.Js.ShouldBe("var n = 1;");
    }

    [Fact]
    public void A_section_that_arrives_after_the_drawer_opens_reloads_the_editor()
    {
        var buffer = new CmsCodeDraftBuffer();
        buffer.Apply(open: true, string.Empty, null, null);
        var session = buffer.EditorSession;

        buffer.Apply(open: true, "<section>new</section>", null, null);

        buffer.EditorSession.ShouldBeGreaterThan(session);
        buffer.Html.ShouldBe("<section>new</section>");
        buffer.TryAcceptHtml(string.Empty).ShouldBeFalse();
        buffer.TryCreateSave(canEditScripts: true, null, out var saved).ShouldBeTrue();
        saved.Html.ShouldBe("<section>new</section>");
    }

    [Fact]
    public void A_source_that_arrives_while_open_replaces_the_empty_editor()
    {
        var buffer = new CmsCodeDraftBuffer();

        buffer.Apply(open: true, null, null, null);
        buffer.Html.ShouldBe(string.Empty);

        buffer.Apply(open: true, "<p>home</p>", "a{}", null);

        buffer.Html.ShouldBe("<p>home</p>");
        buffer.Css.ShouldBe("a{}");
        buffer.TryAcceptHtml(string.Empty).ShouldBeFalse();
        buffer.Html.ShouldBe("<p>home</p>");
    }

    [Fact]
    public void An_edit_after_the_source_is_shown_can_change_and_clear_the_field()
    {
        var buffer = new CmsCodeDraftBuffer();
        buffer.Apply(open: true, "<p>home</p>", "a{}", null);

        buffer.TryAcceptHtml("<p>home</p>!");
        buffer.TryAcceptHtml(string.Empty);

        buffer.Html.ShouldBe(string.Empty);
        buffer.IsDirty.ShouldBeTrue();
        buffer.TryCreateSave(canEditScripts: false, null, out var saved).ShouldBeTrue();
        saved.Html.ShouldBe(string.Empty);
        saved.Css.ShouldBe("a{}");
        saved.Js.ShouldBeNull();
    }

    [Fact]
    public void A_save_that_echoes_the_editor_still_allows_a_later_clear()
    {
        var buffer = new CmsCodeDraftBuffer();
        buffer.Apply(open: true, "<p>home</p>", "a{}", null);
        buffer.TryAcceptHtml("<p>edited</p>");

        buffer.Apply(open: true, "<p>edited</p>", "a{}", null);

        buffer.IsDirty.ShouldBeFalse();
        buffer.TryAcceptHtml(string.Empty).ShouldBeTrue();
        buffer.Html.ShouldBe(string.Empty);
        buffer.IsDirty.ShouldBeTrue();
    }
}
