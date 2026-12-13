using System;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCom.Chat.UsageLimitExceeded")]
public class ChatUsageLimitExceededEto : SufiIntegrationEto
{
    public Guid? SessionId { get; set; }
    public Guid? UserId { get; set; }
    public ChatAiOperationKind? AiOperationKind { get; set; }
    public string ReasonCode { get; set; } = default!;
    public string? LocalizationKey { get; set; }
    public LimitExceededAction Action { get; set; }
}
