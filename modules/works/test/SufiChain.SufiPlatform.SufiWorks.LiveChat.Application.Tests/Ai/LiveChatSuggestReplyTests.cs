using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Application.Tests.Ai;

public class LiveChatSuggestReplyTests
{
    [Fact]
    public void BuildPrompt_IncludesVisitorAndOperatorLines_AndAsksForADraft()
    {
        var prompt = LiveChatSuggestReply.BuildPrompt(
        [
            new ChatMessageDto { SenderKind = ChatMessageSenderKind.Visitor, Body = "Need a refund" },
            new ChatMessageDto { SenderKind = ChatMessageSenderKind.Operator, Body = "Looking into it" },
            new ChatMessageDto { SenderKind = ChatMessageSenderKind.System, Body = " " }
        ]);

        prompt.ShouldContain("Draft only");
        prompt.ShouldContain("Visitor: Need a refund");
        prompt.ShouldContain("Operator: Looking into it");
        prompt.ShouldNotContain("System:");
        prompt.ShouldNotContain("send it");
    }
}
