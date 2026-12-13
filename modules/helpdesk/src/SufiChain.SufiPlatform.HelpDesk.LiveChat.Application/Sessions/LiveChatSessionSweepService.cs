using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Integration;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

/// <summary>
/// Default <see cref="ILiveChatSessionSweepService"/>. Closes idle open sessions through
/// the canonical close path (handoff service + Chat integration + queue notification) so
/// realtime, audit, and ETO side effects are identical to an operator-initiated close.
/// Each iteration is bounded by <see cref="CloseStaleSessionsInput.MaxResultCount"/> and
/// runs inside a unit of work; a per-session failure is logged and skipped so one bad row
/// never aborts the whole sweep.
/// </summary>
public class LiveChatSessionSweepService : SufiApplicationService, ILiveChatSessionSweepService, ITransientDependency
{
    private readonly ILiveChatSessionProfileRepository _sessionRepository;
    private readonly ILiveChatHandoffService _handoffService;
    private readonly ILiveChatChatIntegration _chatIntegration;
    private readonly IChatRealtimeNotifier _realtimeNotifier;

    public LiveChatSessionSweepService(
        ILiveChatSessionProfileRepository sessionRepository,
        ILiveChatHandoffService handoffService,
        ILiveChatChatIntegration chatIntegration,
        IChatRealtimeNotifier realtimeNotifier)
    {
        _sessionRepository = sessionRepository;
        _handoffService = handoffService;
        _chatIntegration = chatIntegration;
        _realtimeNotifier = realtimeNotifier;
    }

    [UnitOfWork]
    public virtual async Task<CloseStaleSessionsResultDto> CloseStaleSessionsAsync(
        CloseStaleSessionsInput input,
        CancellationToken cancellationToken = default)
    {
        var now = Clock.Now;
        var waitingCutoff = input.WaitingIdleSinceUtc ?? now.AddMinutes(-LiveChatConsts.DefaultWaitingIdleCloseMinutes);
        var activeCutoff = input.ActiveIdleSinceUtc ?? now.AddHours(-LiveChatConsts.DefaultActiveIdleCloseHours);
        var max = input.MaxResultCount > 0 ? input.MaxResultCount : LiveChatConsts.SweepMaxResultCount;

        var stale = await _sessionRepository.GetStaleSessionsAsync(waitingCutoff, activeCutoff, max, cancellationToken);

        var closed = 0;
        foreach (var profile in stale)
        {
            // Skip any row that became closed between the query and this iteration
            // (concurrent operator action or a prior iteration in the same batch).
            if (profile.ClosedAt is not null)
            {
                continue;
            }

            try
            {
                await _handoffService.CloseAsync(profile.Id, actorUserId: null, cancellationToken);
                await _chatIntegration.CloseChatSessionAsync(profile.ChatSessionId, closedByUserId: null, cancellationToken);
                closed++;
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex,
                    "LiveChat sweep could not close session {SessionProfileId} (ChatSessionId={ChatSessionId}); skipping.",
                    profile.Id, profile.ChatSessionId);
            }
        }

        if (closed > 0)
        {
            try
            {
                await _realtimeNotifier.NotifyOperatorQueueChangedAsync();
            }
            catch
            {
                // Realtime is optional; the fallback poll keeps operator consoles in sync.
            }
        }

        return new CloseStaleSessionsResultDto { ClosedCount = closed };
    }
}
