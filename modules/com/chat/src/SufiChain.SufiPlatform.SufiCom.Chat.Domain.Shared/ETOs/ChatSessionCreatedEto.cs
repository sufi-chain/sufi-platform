using System;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCom.Chat.SessionCreated")]
public class ChatSessionCreatedEto : SufiIntegrationEto
{
    /// <summary>Persisted chat session id (entity), not the event <see cref="SufiIntegrationEto.Id"/>.</summary>
    public Guid SessionId { get; set; }
    public string? Title { get; set; }
    public AccessMode AccessMode { get; set; }
    public ConversationKind ConversationKind { get; set; }
    public ChannelOrigin ChannelOrigin { get; set; }

    /// <summary>Business channel stamped on the session. Null when the session was not created through a channel.</summary>
    public Guid? ChannelId { get; set; }

    /// <summary>Operator queue copied from the channel. Null when the channel has no queue.</summary>
    public Guid? QueueId { get; set; }

    /// <summary>CRM contact linked from the sender. Null when no contact was matched.</summary>
    public Guid? ContactId { get; set; }

    public DateTime CreatedAt { get; set; }
}
