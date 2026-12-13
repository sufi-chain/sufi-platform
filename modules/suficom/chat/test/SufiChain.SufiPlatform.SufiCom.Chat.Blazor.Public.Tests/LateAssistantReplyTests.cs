using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>
/// 9.4 (sufi-chain#340): the 45s messenger wait is a still-working hint. A reply that arrives
/// after that hint must stay on the transcript. The visitor widget's 18s poll stop was removed
/// for the same reason; rendering VisitorChat needs the full ABP/JS graph, so this pins the
/// shared state the widget writes into.
/// </summary>
public class LateAssistantReplyTests
{
    [Fact]
    public void A_reply_arriving_after_the_still_working_hint_stays_on_the_transcript()
    {
        var sessionId = Guid.NewGuid();
        var state = new ChatMessengerState
        {
            SelectedSessionId = sessionId,
            IsWaitingForAiResponse = true
        };
        state.MarkAiUnavailable();

        var reply = new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            Body = "late reply",
            SenderKind = ChatMessageSenderKind.Assistant,
            CreationTime = DateTime.UtcNow
        };

        var applied = state.ApplyIncomingMessage(reply, sessionId);

        Assert.True(applied);
        Assert.Contains(state.Messages, message => message.Id == reply.Id && message.Body == "late reply");
        Assert.False(state.IsAiUnavailable);
        Assert.False(state.IsWaitingForAiResponse);
    }
}
