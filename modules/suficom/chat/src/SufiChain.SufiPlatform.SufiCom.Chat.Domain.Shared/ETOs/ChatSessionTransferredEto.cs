using System;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

/// <summary>
/// A conversation moved from one business channel's queue to another.
/// Connector metadata is not part of this event: the reply path keeps the connector the customer used.
/// </summary>
[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCom.Chat.SessionTransferred")]
public class ChatSessionTransferredEto : SufiIntegrationEto
{
    public Guid SessionId { get; set; }

    public Guid? FromChannelId { get; set; }

    public Guid ToChannelId { get; set; }

    public Guid? FromQueueId { get; set; }

    public Guid ToQueueId { get; set; }

    public DateTime TransferredAt { get; set; }
}
