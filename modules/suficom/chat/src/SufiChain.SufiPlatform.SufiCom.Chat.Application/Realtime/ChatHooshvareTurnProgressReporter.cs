using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

/// <summary>
/// Bridges ambient hooshvare progress into a chat-session group or an authenticated transient-turn group.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IHooshvareTurnProgressReporter))]
public class ChatHooshvareTurnProgressReporter : IHooshvareTurnProgressReporter, ITransientDependency
{
    protected IHooshvareTurnProgressAccessor ProgressAccessor { get; }
    protected IChatRealtimeNotifier RealtimeNotifier { get; }
    protected IClock Clock { get; }

    public ChatHooshvareTurnProgressReporter(
        IHooshvareTurnProgressAccessor progressAccessor,
        IChatRealtimeNotifier realtimeNotifier,
        IClock clock)
    {
        ProgressAccessor = progressAccessor;
        RealtimeNotifier = realtimeNotifier;
        Clock = clock;
    }

    public virtual Task ReportAsync(HooshvareTurnProgressDto progress, CancellationToken cancellationToken = default)
    {
        var scope = ProgressAccessor.Current;
        if (scope == null)
        {
            return Task.CompletedTask;
        }

        var notification = new ChatAssistantProgressDto
        {
            SessionId = scope.ChatSessionId ?? Guid.Empty,
            TurnId = scope.TurnId,
            TenantId = scope.TenantId,
            Stage = progress.Stage,
            Status = progress.Status,
            ToolName = progress.ToolName,
            Detail = progress.Detail,
            OccurredAt = Clock.Now
        };

        if (scope.TurnId is Guid turnId && turnId != Guid.Empty && scope.UserId is Guid userId && userId != Guid.Empty)
            return RealtimeNotifier.NotifyHooshvareTurnProgressAsync(userId, notification);

        return notification.SessionId != Guid.Empty
            ? RealtimeNotifier.NotifyAssistantProgressAsync(notification)
            : Task.CompletedTask;
    }
}
