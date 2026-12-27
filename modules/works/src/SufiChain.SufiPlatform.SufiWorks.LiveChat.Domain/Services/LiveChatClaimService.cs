using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;

/// <summary>
/// Single entry point for an operator claiming a waiting session. Rejects if the
/// session is already operator-owned, then delegates the guarded transition + audit
/// + ETO emission to <see cref="LiveChatHandoffManager"/>.
/// </summary>
public class LiveChatClaimService : DomainService
{
    private readonly LiveChatHandoffManager _handoffManager;
    private readonly IRepository<LiveChatSessionProfile, Guid> _sessionRepository;

    protected ICurrentUser CurrentUser => LazyServiceProvider.LazyGetRequiredService<ICurrentUser>();

    public LiveChatClaimService(
        LiveChatHandoffManager handoffManager,
        IRepository<LiveChatSessionProfile, Guid> sessionRepository)
    {
        _handoffManager = handoffManager;
        _sessionRepository = sessionRepository;
    }

    public virtual async Task<LiveChatSessionProfile> ClaimAsync(
        Guid sessionProfileId,
        Guid operatorUserId,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        if (operatorUserId == Guid.Empty)
        {
            throw new BusinessException(LiveChatErrorCodes.OperatorNotAvailable);
        }

        var profile = await _sessionRepository.GetAsync(sessionProfileId, cancellationToken: cancellationToken)
            ?? throw new BusinessException(LiveChatErrorCodes.SessionNotFound);

        if (profile.ClosedAt != null)
        {
            throw new BusinessException(LiveChatErrorCodes.SessionAlreadyClosed);
        }

        // Reject if already owned by another operator (mutual exclusivity).
        if (profile.HandoffMode == HandoffMode.Operator
            && profile.AssignedOperatorId is { } current && current != operatorUserId)
        {
            throw new BusinessException(LiveChatErrorCodes.HandoffNotAllowed)
                .WithData("CurrentOperator", current);
        }

        return await _handoffManager.AssignOperatorAsync(
            profile,
            operatorUserId,
            reason: LiveChatHandoffReason.OperatorClaimed,
            actorUserId: actorUserId ?? CurrentUser?.Id,
            cancellationToken: cancellationToken);
    }
}
