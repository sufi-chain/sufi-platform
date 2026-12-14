using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatAiSendLatchTests
{
    [Fact]
    public void Missed_reply_re_enables_send()
    {
        var state = new ChatMessengerState();
        state.IsSendingMessage = true;
        state.BeginAssistantTurn();

        state.ReleaseAfterMissedReply();

        Assert.False(state.IsSendingMessage);
        Assert.False(state.IsWaitingForAiResponse);
        Assert.Equal(0, state.OutstandingAssistantTurns);
        Assert.True(state.IsAiUnavailable);
    }
}
