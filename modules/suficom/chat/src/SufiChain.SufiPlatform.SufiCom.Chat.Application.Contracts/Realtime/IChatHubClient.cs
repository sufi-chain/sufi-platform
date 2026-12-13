using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

public interface IChatHubClient
{
    Task MessageReceived(ChatMessageDto message);

    Task SessionUpdated(ChatSessionDto session);

    Task UsageLimitExceeded(ChatUsageCheckResultDto result);

    /// <summary>
    /// Ephemeral assistant-turn progress (thinking status / tool calls). Not a chat message.
    /// </summary>
    Task AssistantProgress(ChatAssistantProgressDto progress);

    /// <summary>
    /// Fired on the operators group when the livechat queue membership changes.
    /// Carries no payload: clients re-fetch via their own app service so the
    /// notification stays tiny and projection stays server-authoritative.
    /// </summary>
    Task OperatorQueueChanged();

    /// <summary>
    /// Ephemeral operator typing notice for the public session group. Not a chat message.
    /// </summary>
    Task TypingChanged(ChatTypingDto typing);

    /// <summary>
    /// Ephemeral visitor typing notice for operators (operator session / operators groups). Not a chat message.
    /// </summary>
    Task VisitorTypingChanged(ChatTypingDto typing);
}
