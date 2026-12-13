using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatTranscriptMergeTests
{
    [Fact]
    public void Merge_replaces_the_local_row_that_shares_a_client_id_and_keeps_an_unmatched_local()
    {
        var state = new ChatMessengerState();
        var localId = Guid.NewGuid();
        var local = Message(localId, "سلام", ChatMessageSenderKind.Operator, DateTime.UtcNow);
        local.ExtraProperties[ChatMessageExtraPropertyKeys.ClientMessageId] = localId.ToString("D");
        state.Messages.Add(local);

        var serverUser = Message(Guid.NewGuid(), "سلام", ChatMessageSenderKind.Operator, local.CreationTime);
        serverUser.ExtraProperties[ChatMessageExtraPropertyKeys.ClientMessageId] = localId.ToString("D");
        var serverAssistant = Message(Guid.NewGuid(), "جواب", ChatMessageSenderKind.Assistant, local.CreationTime.AddSeconds(1));

        state.MergeServerMessages([serverUser, serverAssistant]);

        Assert.Equal(2, state.Messages.Count);
        Assert.Equal(serverUser.Id, state.Messages[0].Id);
        Assert.Equal(serverAssistant.Id, state.Messages[1].Id);
        Assert.True(state.TranscriptVersion > 0);

        var pending = Message(Guid.NewGuid(), "بعدی", ChatMessageSenderKind.Operator, local.CreationTime.AddMinutes(1));
        state.Messages.Add(pending);
        state.MergeServerMessages([serverUser]);

        Assert.Contains(state.Messages, message => message.Id == pending.Id);
        Assert.Single(state.Messages, message => message.Id == serverUser.Id);
    }

    [Fact]
    public void Empty_server_page_does_not_clear_local_messages()
    {
        var state = new ChatMessengerState();
        state.Messages.Add(Message(Guid.NewGuid(), "هنوز اینجاست", ChatMessageSenderKind.Operator, DateTime.UtcNow));

        state.MergeServerMessages([]);

        Assert.Single(state.Messages);
        Assert.Equal(0, state.TranscriptVersion);
    }

    private static ChatMessageDto Message(Guid id, string body, ChatMessageSenderKind sender, DateTime created)
    {
        return new ChatMessageDto
        {
            Id = id,
            Body = body,
            SenderKind = sender,
            CreationTime = created
        };
    }
}
