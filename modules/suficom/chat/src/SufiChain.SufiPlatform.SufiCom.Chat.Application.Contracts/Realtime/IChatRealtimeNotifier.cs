using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

public interface IChatRealtimeNotifier
{
    Task NotifyMessageSentAsync(ChatMessageDto message);

    Task NotifySessionUpdatedAsync(ChatSessionDto session);

    Task NotifyUsageLimitExceededAsync(Guid sessionId, ChatUsageCheckResultDto result);

    /// <summary>
    /// Pushes ephemeral assistant-turn progress (RAG / MCP tool status) to the session group.
    /// </summary>
    Task NotifyAssistantProgressAsync(ChatAssistantProgressDto progress);

    Task NotifyHooshvareTurnProgressAsync(Guid userId, ChatAssistantProgressDto progress);

    /// <summary>
    /// Notifies all connected operator consoles that the livechat queue
    /// (waiting / operator-active / AI-active) membership has changed.
    /// </summary>
    Task NotifyOperatorQueueChangedAsync();
}
