using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages;

public interface IChatAssistantTurnProcessor
{
    Task ProcessAsync(ChatMessageSentEto eventData);
}
