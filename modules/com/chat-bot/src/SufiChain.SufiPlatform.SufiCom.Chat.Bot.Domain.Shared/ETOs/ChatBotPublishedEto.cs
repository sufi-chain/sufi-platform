using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCom.Chat.Bot.Published")]
public class ChatBotPublishedEto : SufiIntegrationEto
{
    public Guid BotDefinitionId { get; set; }

    public Guid FlowId { get; set; }

    public int Version { get; set; }
}
