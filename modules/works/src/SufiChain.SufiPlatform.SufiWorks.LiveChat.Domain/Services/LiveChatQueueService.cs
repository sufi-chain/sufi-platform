using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;

public class LiveChatQueueService : DomainService, ILiveChatQueueService
{
    private readonly ILiveChatSessionProfileRepository _sessionRepository;

    public LiveChatQueueService(ILiveChatSessionProfileRepository sessionRepository)
    {
        _sessionRepository = sessionRepository;
    }

    public virtual async Task<List<LiveChatQueueItem>> GetWaitingAsync(
        Guid? inboxId = null,
        int waitWarnMinutes = LiveChatConsts.DefaultQueueWaitWarnMinutes,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default)
    {
        var now = Clock.Now;
        var sessions = await _sessionRepository.GetWaitingQueueAsync(inboxId, operatorUserId: null, maxResultCount, cancellationToken);
        return sessions.Select(s => ToItem(s, now, waitWarnMinutes)).ToList();
    }

    public virtual async Task<List<LiveChatQueueItem>> GetMyActiveAsync(Guid operatorUserId, int maxResultCount = 100, CancellationToken cancellationToken = default, Guid? inboxId = null)
    {
        if (operatorUserId == Guid.Empty)
        {
            return new List<LiveChatQueueItem>();
        }

        var now = Clock.Now;
        var sessions = await _sessionRepository.GetActiveByOperatorAsync(operatorUserId, maxResultCount, cancellationToken, inboxId);
        return sessions.Select(s => ToItem(s, now)).ToList();
    }

    public virtual async Task<List<LiveChatQueueItem>> GetTeamActiveAsync(IReadOnlyCollection<Guid> operatorUserIds, int maxResultCount = 200, CancellationToken cancellationToken = default)
    {
        if (operatorUserIds is null || operatorUserIds.Count == 0)
        {
            return new List<LiveChatQueueItem>();
        }

        var now = Clock.Now;
        var result = new List<LiveChatQueueItem>();
        foreach (var operatorId in operatorUserIds.Distinct())
        {
            var sessions = await _sessionRepository.GetActiveByOperatorAsync(operatorId, maxResultCount, cancellationToken);
            result.AddRange(sessions.Select(s => ToItem(s, now)));
        }

        return result
            .DistinctBy(x => x.SessionProfileId)
            .Take(maxResultCount)
            .ToList();
    }

    public virtual async Task<List<LiveChatQueueItem>> GetAiActiveAsync(Guid? inboxId = null, int maxResultCount = 100, CancellationToken cancellationToken = default)
    {
        var now = Clock.Now;
        var sessions = await _sessionRepository.GetAiActiveAsync(inboxId, maxResultCount, cancellationToken);
        return sessions.Select(s => ToItem(s, now)).ToList();
    }

    protected static LiveChatQueueItem ToItem(LiveChatSessionProfile s, DateTime now, int waitWarnMinutes = 0)
    {
        int? waitingSeconds = null;
        var isAwaitingWarning = false;

        if (s.HandoffMode == HandoffMode.Waiting && s.QueuedAt != null)
        {
            waitingSeconds = LiveChatWait.ElapsedSeconds(s.QueuedAt.Value, now);
            isAwaitingWarning = waitWarnMinutes > 0 && waitingSeconds >= waitWarnMinutes * 60;
        }

        return new LiveChatQueueItem
        {
            SessionProfileId = s.Id,
            ChatSessionId = s.ChatSessionId,
            InboxId = s.InboxId,
            ProjectId = s.ProjectId,
            HandoffMode = s.HandoffMode,
            AssignedOperatorId = s.AssignedOperatorId,
            VisitorDisplayName = s.VisitorDisplayName,
            IsAnonymous = s.IsAnonymous,
            QueuedAt = s.QueuedAt,
            WaitingSeconds = waitingSeconds,
            IsAwaitingWarning = isAwaitingWarning
        };
    }
}
