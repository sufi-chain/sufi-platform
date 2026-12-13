using System;
using System.Collections.Generic;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsHooshvareReplyTextTests
{
    private static readonly IReadOnlyDictionary<string, string?> Headings =
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["s-64b28e49"] = "معرفی خدمات" };

    [Fact]
    public void Known_section_id_becomes_its_heading()
    {
        CmsHooshvareReplyText.ReplaceSectionIds("بخش `s-64b28e49` را بازنویسی کردم.", Headings, "«{0}»", "این بخش")
            .ShouldBe("بخش «معرفی خدمات» را بازنویسی کردم.");
    }

    [Fact]
    public void Unknown_section_id_becomes_the_fallback()
    {
        CmsHooshvareReplyText.ReplaceSectionIds("Updated s-0a1b2c3d.", Headings, "the \"{0}\" section", "this section")
            .ShouldBe("Updated this section.");
    }

    [Theory]
    [InlineData("class s-64b28e49x stays")]
    [InlineData("data-s-64b28e49 stays")]
    [InlineData("nothing to do")]
    public void Text_without_a_standalone_section_id_is_unchanged(string reply)
    {
        CmsHooshvareReplyText.ReplaceSectionIds(reply, Headings, "«{0}»", "این بخش").ShouldBe(reply);
    }

    [Fact]
    public void Null_reply_is_empty()
    {
        CmsHooshvareReplyText.ReplaceSectionIds(null, Headings, "«{0}»", "این بخش").ShouldBe(string.Empty);
    }

    [Fact]
    public void The_status_token_is_replaced_with_the_warning()
    {
        var warning = "این تغییر منتظر تأیید شماست. تا وقتی آن را نپذیرید، چیزی ذخیره نمی‌شود.";
        var reply = CmsHooshvareReplyText.ReplaceWaitingConfirmation(
            "بخش تماس اضافه شد. WaitingForUserConfirmation",
            warning);

        reply.ShouldBe("بخش تماس اضافه شد. " + warning);
        reply.ShouldNotContain(CmsHooshvareReplyText.WaitingForUserConfirmation);
    }

    [Fact]
    public void Internal_status_tokens_are_not_rendered()
    {
        var warning = "This change is waiting for your confirmation.";
        var presented = CmsHooshvareReplyText.Present(
            "The contact form is ready. pending_confirmation {\"FormAttached\": true}",
            warning);

        presented.Text.ShouldContain(warning);
        presented.Text.ShouldNotContain("pending_confirmation");
        presented.Text.ShouldNotContain("FormAttached");
        presented.IsNotice.ShouldBeTrue();
    }

    [Fact]
    public void Text_without_the_token_is_unchanged()
    {
        const string reply = "بخش تماس اضافه شد.";
        CmsHooshvareReplyText.ContainsWaitingConfirmation(reply).ShouldBeFalse();
        CmsHooshvareReplyText.ReplaceWaitingConfirmation(reply, "warning").ShouldBe(reply);
    }
}
