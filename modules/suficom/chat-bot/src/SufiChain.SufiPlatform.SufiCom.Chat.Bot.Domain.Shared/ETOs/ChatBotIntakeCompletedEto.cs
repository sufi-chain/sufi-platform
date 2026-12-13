using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCom.Chat.Bot.IntakeCompleted")]
public class ChatBotIntakeCompletedEto : SufiIntegrationEto
{
    public Guid SessionStateId { get; set; }

    public Guid ChatSessionId { get; set; }

    public Guid BotDefinitionId { get; set; }

    public Guid FlowId { get; set; }

    public int FlowVersion { get; set; }
}
