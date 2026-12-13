using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>
/// A fake SiteBuilder model emits the section tool calls, then a reply. The draft must contain the
/// published contact form, the preview must show that same key, and the docked panel must show a
/// localized warning instead of the confirmation enum or the section HTML.
/// </summary>
public class CmsSiteBuilderFakeModelTests
{
    private const string ContactKey = "contact_form";

    private static readonly CmsPublishedForm[] PublishedForms =
    {
        new(ContactKey, "تماس با ما"),
        new("qaag_workshop_registration", "ثبت‌نام کارگاه")
    };

    private static readonly IReadOnlyDictionary<string, string> Warnings = new Dictionary<string, string>
    {
        ["en"] = "This change is waiting for you to confirm it. Nothing is saved until you accept.",
        ["fa"] = "این تغییر منتظر تأیید شماست. تا وقتی آن را نپذیرید، چیزی ذخیره نمی‌شود.",
        ["ar"] = "هذا التغيير بانتظار تأكيدك. لن يُحفظ شيء حتى تقبله.",
        ["es"] = "Este cambio espera tu confirmación. No se guarda nada hasta que lo aceptes."
    };

    private sealed record ToolCall(string Name, string Html);

    private sealed class FakeModel
    {
        public required IReadOnlyList<ToolCall> ToolCalls { get; init; }
        public required string Reply { get; init; }
    }

    [Fact]
    public async Task Contact_section_on_an_unpublished_draft_attaches_the_form_the_preview_shows()
    {
        const string page = "<section data-cms-section=\"s-home\"><h1>خانه</h1></section>";
        var model = new FakeModel
        {
            ToolCalls =
            [
                new ToolCall("cms.insert_section", """
                    <section class="contact">
                      <h2>تماس با ما</h2>
                      <p>پیام بگذارید.</p>
                      <form><label>نام</label><input name="name"><button>ارسال</button></form>
                    </section>
                    """)
            ],
            Reply = """
                I added a form block.
                <section><h2>Contact</h2><cms-block name="form" form="contact_form"></cms-block></section>
                WaitingForUserConfirmation
                """
        };

        var stored = page;
        string? reportedKey = null;
        foreach (var call in model.ToolCalls)
        {
            call.Name.ShouldBe("cms.insert_section");
            var outcome = Apply(call.Html);
            outcome.Status.ShouldBe(CmsHooshvareReplyText.PendingConfirmationStatus);
            outcome.Status.ShouldNotBe(CmsHooshvareReplyText.WaitingForUserConfirmation);
            outcome.FormAttached.ShouldBeTrue();
            outcome.FormKey.ShouldBe(ContactKey);
            outcome.Html.ShouldContain("<cms-block name=\"form\" form=\"" + ContactKey + "\">");
            outcome.Html.ShouldNotContain("<form");
            outcome.PreviewHtml.ShouldContain("data-cms-form=\"" + ContactKey + "\"");
            outcome.PreviewHtml.ShouldContain("cms-form__preview");
            outcome.PreviewHtml.ShouldNotContain("<cms-block");
            outcome.PreviewHtml.ShouldNotContain("<form");
            CmsFormBlockBinder.ContainsBoundKey(outcome.Html, outcome.FormKey).ShouldBeTrue();
            CmsFormBlockBinder.ContainsBoundKey(outcome.PreviewHtml, outcome.FormKey).ShouldBeFalse();
            reportedKey = outcome.FormKey;
            stored += outcome.Html;
        }

        reportedKey.ShouldBe(ContactKey);
        CmsFormBlockBinder.ContainsBoundKey(stored, ContactKey).ShouldBeTrue();
        stored.ShouldNotContain("WaitingForUserConfirmation");

        var conversation = CmsHooshvareConversationReplyTests.CreateConversation(
            RuntimeThatSays(model.Reply));
        conversation.WaitingConfirmationWarning = Warnings["fa"];

        var ok = await conversation.SendAsync(
            new ChatComposerSendRequest { Body = "یک بخش تماس با ما اضافه کن" },
            new Dictionary<string, string>(),
            "failed");

        ok.ShouldBeTrue();
        conversation.LatestReplyIsNotice.ShouldBeTrue();
        conversation.LatestReply.ShouldNotBeNull();
        conversation.LatestReply.ShouldContain(Warnings["fa"]);
        conversation.LatestReply.ShouldNotContain(CmsHooshvareReplyText.WaitingForUserConfirmation);
        conversation.LatestReply.ShouldNotContain("<");
        conversation.LatestReply.ShouldNotContain("cms-block");
        conversation.State.Messages.ShouldNotContain(message => message.Body.Contains('<') || message.Body.Contains("WaitingForUserConfirmation"));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Each_culture_replaces_the_status_and_drops_the_html_dump(string culture)
    {
        var presented = CmsHooshvareReplyText.Present(
            "بخش تماس اضافه شد. &lt;section&gt;&lt;cms-block name=\"form\"&gt;&lt;/cms-block&gt;&lt;/section&gt; WaitingForUserConfirmation",
            Warnings[culture]);

        presented.IsNotice.ShouldBeTrue();
        presented.Text.ShouldContain(Warnings[culture]);
        presented.Text.ShouldNotContain(CmsHooshvareReplyText.WaitingForUserConfirmation);
        presented.Text.ShouldNotContain("<");
        presented.Text.ShouldNotContain("&lt;");
    }

    [Fact]
    public async Task A_failed_turn_does_not_dump_html_in_the_docked_panel()
    {
        var runtime = SubstituteRuntimeThatThrows();
        var conversation = CmsHooshvareConversationReplyTests.CreateConversation(runtime);
        conversation.WaitingConfirmationWarning = Warnings["en"];

        var ok = await conversation.SendAsync(
            new ChatComposerSendRequest { Body = "add a contact form" },
            new Dictionary<string, string>(),
            "<section><h2>Contact</h2></section> WaitingForUserConfirmation");

        ok.ShouldBeFalse();
        conversation.LatestReplyIsNotice.ShouldBeTrue();
        conversation.LatestReply.ShouldNotBeNull();
        conversation.LatestReply.ShouldContain(Warnings["en"]);
        conversation.LatestReply.ShouldNotContain("<");
        conversation.LatestReply.ShouldNotContain(CmsHooshvareReplyText.WaitingForUserConfirmation);
    }

    [Fact]
    public void A_non_contact_section_is_not_given_a_random_form()
    {
        var html = "<section><h2>درباره ما</h2><p>سلام</p></section>";
        var outcome = Apply(html);

        outcome.FormAttached.ShouldBeFalse();
        outcome.Html.ShouldBe(html);
        outcome.PreviewHtml.ShouldBe(html);
    }

    [Fact]
    public void An_empty_form_block_is_bound_to_the_contact_form()
    {
        var outcome = Apply("""<section><h2>Contact</h2><cms-block name="form"></cms-block></section>""");

        outcome.FormAttached.ShouldBeTrue();
        outcome.FormKey.ShouldBe(ContactKey);
        outcome.PreviewHtml.ShouldContain("data-cms-form=\"" + ContactKey + "\"");
    }

    private static SectionOutcome Apply(string html)
    {
        var bound = CmsFormBlockBinder.Bind(html, PublishedForms);
        var key = CmsFormBlockBinder.ReadBoundKey(bound);
        return new SectionOutcome(
            bound,
            key,
            CmsFormBlockBinder.ContainsBoundKey(bound, key),
            CmsHooshvareReplyText.PendingConfirmationStatus,
            CmsFormBlockBinder.ToPreviewHtml(bound));
    }

    private readonly record struct SectionOutcome(
        string Html,
        string? FormKey,
        bool FormAttached,
        string Status,
        string PreviewHtml);

    private static IHooshvareRuntimeAppService RuntimeThatSays(string message)
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = message });
        return runtime;
    }

    private static IHooshvareRuntimeAppService SubstituteRuntimeThatThrows()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns<HooshvareRuntimeResultDto>(_ => throw new InvalidOperationException("tool failed"));
        return runtime;
    }
}
