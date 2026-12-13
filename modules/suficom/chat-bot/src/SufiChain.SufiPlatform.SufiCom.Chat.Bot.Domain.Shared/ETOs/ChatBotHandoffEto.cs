using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.ETOs;

/// <summary>
/// Published when a bot session is handed to an operator.
/// HelpDesk LiveChat already listens to Chat sessions. A later subscriber may listen for this
/// event and reuse <see cref="ChatSessionId"/>. Chat Bot v1 does not reference HelpDesk.
/// </summary>
[Serializable]
[EventName("SufiChain.SufiPlatform.SufiCom.Chat.Bot.Handoff")]
public class ChatBotHandoffEto : SufiIntegrationEto
{
    public Guid SessionStateId { get; set; }

    public Guid ChatSessionId { get; set; }

    public Guid BotDefinitionId { get; set; }

    public BotChannelType ChannelType { get; set; }
}
