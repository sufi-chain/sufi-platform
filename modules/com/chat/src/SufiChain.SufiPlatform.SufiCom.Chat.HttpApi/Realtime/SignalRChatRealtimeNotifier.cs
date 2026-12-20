using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IChatRealtimeNotifier))]
public class SignalRChatRealtimeNotifier : IChatRealtimeNotifier, ITransientDependency
{
    protected IHubContext<ChatHub, IChatHubClient> HubContext { get; }

    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    protected ILogger<SignalRChatRealtimeNotifier> Logger { get; }

    public SignalRChatRealtimeNotifier(
        IHubContext<ChatHub, IChatHubClient> hubContext,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<SignalRChatRealtimeNotifier> logger)
    {
        HubContext = hubContext;
        UnitOfWorkManager = unitOfWorkManager;
        Logger = logger;
    }

    /// <summary>
    /// sufi-chain#548: an internal note goes only to the operator-only session group. The public session
    /// group is joined by the visitor widget, so sending a note there would leak it to the visitor.
    /// </summary>
    public virtual Task NotifyMessageSentAsync(ChatMessageDto message)
    {
        if (message.IsInternal)
        {
            return HubContext.Clients
                .Group(ChatRealtimeGroups.OperatorSession(message.SessionId))
                .MessageReceived(message);
        }

        // Visitor widgets join the public session group. The operator console also joins
        // the operator-only group for typing and notes. Deliver public messages to both
        // so a missed session-group join still updates the operator transcript (HDL-15).
        return Task.WhenAll(
            HubContext.Clients.Group(ChatRealtimeGroups.Session(message.SessionId)).MessageReceived(message),
            HubContext.Clients.Group(ChatRealtimeGroups.OperatorSession(message.SessionId)).MessageReceived(message));
    }

    public virtual Task NotifySessionUpdatedAsync(ChatSessionDto session)
    {
        return HubContext.Clients
            .Group(ChatRealtimeGroups.Session(session.Id))
            .SessionUpdated(session);
    }

    public virtual Task NotifyUsageLimitExceededAsync(Guid sessionId, ChatUsageCheckResultDto result)
    {
        return HubContext.Clients
            .Group(ChatRealtimeGroups.Session(sessionId))
            .UsageLimitExceeded(result);
    }

    public virtual Task NotifyAssistantProgressAsync(ChatAssistantProgressDto progress)
    {
        return HubContext.Clients
            .Group(ChatRealtimeGroups.Session(progress.SessionId))
            .AssistantProgress(progress);
    }

    public virtual Task NotifyHooshvareTurnProgressAsync(Guid userId, ChatAssistantProgressDto progress)
    {
        if (progress.TurnId is not Guid turnId || turnId == Guid.Empty || userId == Guid.Empty)
            throw new ArgumentException("A turn id and owner are required for hooshvare progress.");

        return HubContext.Clients
            .Group(ChatRealtimeGroups.HooshvareTurn(turnId, userId, progress.TenantId))
            .AssistantProgress(progress);
    }

    public virtual Task NotifyOperatorQueueChangedAsync()
    {
        // Clients re-fetch queue projections from the DB. If we broadcast inside the ambient
        // UoW, other circuits query before commit and see a stale empty queue (then only the
        // 30s poll picks it up). Defer until the unit of work completes successfully.
        var hubContext = HubContext;
        var uow = UnitOfWorkManager.Current;
        if (uow == null)
        {
            Logger.LogDebug("Broadcasting OperatorQueueChanged immediately (no ambient UoW).");
            return BroadcastOperatorQueueChangedAsync(hubContext);
        }

        Logger.LogDebug("Scheduling OperatorQueueChanged broadcast after UoW commit.");
        uow.OnCompleted(() => BroadcastOperatorQueueChangedAsync(hubContext));
        return Task.CompletedTask;
    }

    protected virtual Task BroadcastOperatorQueueChangedAsync(IHubContext<ChatHub, IChatHubClient> hubContext)
    {
        Logger.LogDebug("Broadcasting OperatorQueueChanged to operators group.");
        return hubContext.Clients
            .Group(ChatRealtimeGroups.Operators())
            .OperatorQueueChanged();
    }
}
