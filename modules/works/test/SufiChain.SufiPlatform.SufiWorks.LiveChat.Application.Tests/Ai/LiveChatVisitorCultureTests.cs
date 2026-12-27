using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

/// <summary>
/// sufi-chain#386: the AI opening prompt is built by a background worker with no request
/// culture, so the visitor widget's culture has to be carried on the Chat session and
/// normalized before it is used for a culture lookup.
/// </summary>
public class LiveChatVisitorCultureTests
{
    [Theory]
    [InlineData("fa", "fa")]
    [InlineData("fa-IR", "fa")]
    [InlineData("fa_IR", "fa")]
    [InlineData("en-US", "en")]
    [InlineData("  ar  ", "ar")]
    [InlineData("ES", "es")]
    public void Normalize_keeps_the_language_tag_only(string input, string expected)
    {
        LiveChatSessionProfile.NormalizeCulture(input).ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("f")]
    [InlineData("verylongsubtag-fa")]
    [InlineData("f4")]
    [InlineData("<script>")]
    public void Normalize_rejects_anything_unusable(string? input)
    {
        LiveChatSessionProfile.NormalizeCulture(input).ShouldBeNull();
    }

    [Fact]
    public void Normalize_is_a_shape_guard_only()
    {
        // NormalizeCulture keeps the first subtag when it *looks* like a language tag; it must
        // not consult the culture database. A well-formed but unknown tag therefore survives
        // normalization, and the AI turn is what drops it via CultureInfo. CultureInfo.GetCultureInfo
        // is permissive on ICU and strict on NLS, so this test asserts the guard only and never
        // relies on a platform-specific resolution result.
        LiveChatSessionProfile.NormalizeCulture("this-language-tag-is-too-long").ShouldBe("this");
        LiveChatSessionProfile.NormalizeCulture("zz").ShouldBe("zz");
    }

    [Fact]
    public void Visitor_culture_is_stored_on_the_chat_session_extra_properties_key()
    {
        // The AI turn reads this exact key; changing it silently breaks the greeting language.
        LiveChatConsts.LiveChatVisitorCultureKey.ShouldBe("livechat.visitorCulture");
    }
}
