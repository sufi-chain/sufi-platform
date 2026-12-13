using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Messages;

public class ChatClientMessageIdTests
{
    [Fact]
    public void Repeated_client_message_id_is_not_saved_twice()
    {
        var clientMessageId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var saved = new Dictionary<string, object>
        {
            [ChatMessageExtraPropertyKeys.ClientMessageId] = clientMessageId.ToString("D")
        };

        Assert.True(ChatClientMessageId.IsRepeat(saved, clientMessageId));
        Assert.False(ChatClientMessageId.IsRepeat(saved, Guid.NewGuid()));
        Assert.False(ChatClientMessageId.IsRepeat(new Dictionary<string, object>(), clientMessageId));
    }
}
