using System;
using System.Collections.Generic;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCom.Chat.MessageSent")]
public class ChatMessageSentEto : SufiIntegrationEto
{
    /// <summary>Persisted chat message id (entity), not the event <see cref="SufiIntegrationEto.Id"/>.</summary>
    public Guid MessageId { get; set; }
    public Guid SessionId { get; set; }
    public ChatMessageSenderKind SenderKind { get; set; }
    public Guid? SenderUserId { get; set; }
    public string? AnonymousVisitorId { get; set; }
    public bool IsInternal { get; set; }
    public List<Guid> AttachmentFileIds { get; set; } = new();
    public DateTime SentAt { get; set; }

    public Guid? ModelConfigurationId { get; set; }

    public string? ReasoningEffort { get; set; }

    /// <summary>UI culture of the sender, so a background turn can localize its notice.</summary>
    public string? UiCulture { get; set; }
}
