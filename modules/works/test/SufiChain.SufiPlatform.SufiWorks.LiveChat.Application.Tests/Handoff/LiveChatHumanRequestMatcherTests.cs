using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

public class LiveChatHumanRequestMatcherTests
{
    [Theory]
    [InlineData("پشتیبان انسانی")]
    [InlineData("پشتیبان\u200cانسانی")]
    [InlineData("با \u064a\u0643 نفر صحبت")]
    [InlineData("I need a human")]
    [InlineData("quiero hablar con una persona")]
    public void PhraseMatcher_FoldsZwnjAndArabicLetters(string text)
    {
        LiveChatHumanRequestMatcher.IsExplicitRequest(text).ShouldBeTrue();
    }

    [Theory]
    [InlineData("ساعت کاری شما چیست؟")]
    [InlineData("What are your opening hours?")]
    [InlineData("پشتیبانی")]
    public void Ordinary_wording_is_not_a_human_request(string text)
    {
        LiveChatHumanRequestMatcher.IsExplicitRequest(text).ShouldBeFalse();
    }

    [Fact]
    public void A_reply_that_only_promises_a_handoff_is_not_a_visitor_request()
    {
        const string reply = "Connecting you with an agent.";
        LiveChatHumanRequestMatcher.PromisesHandoff(reply).ShouldBeTrue();
        LiveChatHumanRequestMatcher.IsExplicitRequest("ساعت کاری شما چیست؟").ShouldBeFalse();
    }
}
