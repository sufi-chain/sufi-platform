using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

/// <summary>
/// No-op realtime notifier used when SignalR hub wiring is not present.
/// Must stay replaceable by <c>SignalRChatRealtimeNotifier</c>; prefer TryRegister semantics
/// so a later hub notifier always wins without duplicate descriptors.
/// </summary>
[Dependency(TryRegister = true)]
public class NullChatRealtimeNotifier : IChatRealtimeNotifier, ISingletonDependency
{
    public Task NotifyMessageSentAsync(ChatMessageDto message)
    {
        return Task.CompletedTask;
    }

    public Task NotifySessionUpdatedAsync(ChatSessionDto session)
    {
        return Task.CompletedTask;
    }

    public Task NotifyUsageLimitExceededAsync(Guid sessionId, ChatUsageCheckResultDto result)
    {
        return Task.CompletedTask;
    }

    public Task NotifyAssistantProgressAsync(ChatAssistantProgressDto progress)
    {
        return Task.CompletedTask;
    }

    public Task NotifyOperatorQueueChangedAsync()
    {
        return Task.CompletedTask;
    }

    public Task NotifyHooshvareTurnProgressAsync(Guid userId, ChatAssistantProgressDto progress)
        => Task.CompletedTask;
}
