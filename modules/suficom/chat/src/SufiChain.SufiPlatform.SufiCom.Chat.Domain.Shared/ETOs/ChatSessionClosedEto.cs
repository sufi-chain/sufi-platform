using System;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCom.Chat.SessionClosed")]
public class ChatSessionClosedEto : SufiIntegrationEto
{
    /// <summary>Persisted chat session id (entity), not the event <see cref="SufiIntegrationEto.Id"/>.</summary>
    public Guid SessionId { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public DateTime ClosedAt { get; set; }
}
