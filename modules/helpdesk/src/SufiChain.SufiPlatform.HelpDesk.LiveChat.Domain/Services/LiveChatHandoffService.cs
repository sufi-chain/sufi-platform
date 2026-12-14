using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Services;

public class LiveChatHandoffService : DomainService, ILiveChatHandoffService
{
    private readonly LiveChatHandoffManager _handoffManager;
    private readonly IRepository<LiveChatSessionProfile, Guid> _sessionRepository;
    private readonly ILiveChatInboxConfigRepository _inboxRepository;

    protected ICurrentUser CurrentUser => LazyServiceProvider.LazyGetRequiredService<ICurrentUser>();

    public LiveChatHandoffService(
        LiveChatHandoffManager handoffManager,
        IRepository<LiveChatSessionProfile, Guid> sessionRepository,
        ILiveChatInboxConfigRepository inboxRepository)
    {
        _handoffManager = handoffManager;
        _sessionRepository = sessionRepository;
        _inboxRepository = inboxRepository;
    }

    public virtual async Task<LiveChatSessionProfile> ClaimAsync(Guid sessionProfileId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        var profile = await GetSessionAsync(sessionProfileId, cancellationToken);
        EnsureNotClosed(profile);
        var operatorId = actorUserId ?? CurrentUser?.Id ?? Guid.Empty;
        if (operatorId == Guid.Empty)
        {
            throw new BusinessException(LiveChatErrorCodes.OperatorNotAvailable);
        }

        return await _handoffManager.AssignOperatorAsync(
            profile, operatorId, LiveChatHandoffReason.OperatorClaimed, actorUserId, cancellationToken);
    }

    public virtual async Task<LiveChatSessionProfile> TransferToOperatorAsync(Guid sessionProfileId, Guid operatorUserId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        if (operatorUserId == Guid.Empty)
        {
            throw new BusinessException(LiveChatErrorCodes.OperatorNotAvailable);
        }

        var profile = await GetSessionAsync(sessionProfileId, cancellationToken);
        EnsureNotClosed(profile);

        // Reassign: operator → operator (OperatorClaimed reason captures any claim).
        return await _handoffManager.AssignOperatorAsync(
            profile, operatorUserId, LiveChatHandoffReason.OperatorClaimed, actorUserId, cancellationToken);
    }

    public virtual async Task<LiveChatSessionProfile> TakeOverAsync(Guid sessionProfileId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        var profile = await GetSessionAsync(sessionProfileId, cancellationToken);
        EnsureNotClosed(profile);

        var inbox = await GetInboxAsync(profile.InboxId, cancellationToken);
        if (!inbox.AllowAiToOperatorHandoff)
        {
            throw new BusinessException(LiveChatErrorCodes.HandoffNotAllowed)
                .WithData("Reason", "AI→operator takeover disabled for this inbox");
        }

        var operatorId = actorUserId ?? CurrentUser?.Id ?? Guid.Empty;
        return await _handoffManager.TakeOverAsync(profile, operatorId, actorUserId, cancellationToken);
    }

    public virtual async Task<LiveChatSessionProfile> TransferToAiAsync(Guid sessionProfileId, Guid? workspaceId = null, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        var profile = await GetSessionAsync(sessionProfileId, cancellationToken);
        EnsureNotClosed(profile);

        var inbox = await GetInboxAsync(profile.InboxId, cancellationToken);
        if (!inbox.AiEnabled)
        {
            throw new BusinessException(LiveChatErrorCodes.AiNotConfigured)
                .WithData("Reason", "AI is not enabled for this inbox");
        }

        var isInitialStartWithAi =
            profile.HandoffMode == HandoffMode.Waiting &&
            inbox.InitialHandoffMode == LiveChatInitialHandoffMode.StartWithAi &&
            actorUserId is null;

        if (!inbox.AllowOperatorToAiHandoff && !isInitialStartWithAi)
        {
            throw new BusinessException(LiveChatErrorCodes.HandoffNotAllowed)
                .WithData("Reason", "Operator→AI handoff disabled for this inbox");
        }

        if (!workspaceId.HasValue || workspaceId == Guid.Empty)
        {
            throw new BusinessException(LiveChatErrorCodes.AiNotConfigured)
                .WithData("Reason", "AI workspace id is required");
        }

        return await _handoffManager.GiveToAiAsync(profile, workspaceId.Value, actorUserId, cancellationToken);
    }

    public virtual async Task<LiveChatSessionProfile> ReturnToWaitingAsync(Guid sessionProfileId, LiveChatHandoffReason reason, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        var profile = await GetSessionAsync(sessionProfileId, cancellationToken);
        EnsureNotClosed(profile);
        return await _handoffManager.ReturnToWaitingAsync(profile, reason, actorUserId, cancellationToken);
    }

    public virtual async Task<LiveChatSessionProfile> CloseAsync(Guid sessionProfileId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        var profile = await GetSessionAsync(sessionProfileId, cancellationToken);
        var inbox = await GetInboxAsync(profile.InboxId, cancellationToken);

        profile = await _handoffManager.CloseAsync(profile, actorUserId, cancellationToken);

        // Optional auto-ticket-on-close. Domain does NOT depend on Ticketing;
        // the Application layer overrides this hook (Phase 10) to bridge the modules.
        if (inbox.AutoCreateTicketOnClose)
        {
            await OnSessionClosedWithAutoTicketAsync(profile, inbox, actorUserId, cancellationToken);
        }

        return profile;
    }

    /// <summary>
    /// Extension point for auto-create-ticket-on-close. The default (domain) implementation
    /// is a no-op; the Application layer overrides it (Phase 10) to invoke Ticketing's
    /// <c>CreateTicketFromChat</c> when that module is present.
    /// </summary>
    protected virtual Task OnSessionClosedWithAutoTicketAsync(
        LiveChatSessionProfile profile,
        LiveChatInboxConfig inbox,
        Guid? actorUserId,
        CancellationToken cancellationToken)
        => Task.CompletedTask;

    protected virtual async Task<LiveChatSessionProfile> GetSessionAsync(Guid sessionProfileId, CancellationToken cancellationToken)
    {
        return await _sessionRepository.GetAsync(sessionProfileId, cancellationToken: cancellationToken)
            ?? throw new BusinessException(LiveChatErrorCodes.SessionNotFound);
    }

    protected virtual async Task<LiveChatInboxConfig> GetInboxAsync(Guid inboxId, CancellationToken cancellationToken)
    {
        return await _inboxRepository.GetAsync(inboxId, cancellationToken: cancellationToken)
            ?? throw new BusinessException(LiveChatErrorCodes.InboxNotFound);
    }

    protected static void EnsureNotClosed(LiveChatSessionProfile profile)
    {
        if (profile.ClosedAt != null)
        {
            throw new BusinessException(LiveChatErrorCodes.SessionAlreadyClosed);
        }
    }
}
