using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;

/// <summary>
/// Single sanctioned entry point for LiveChat handoff transitions. Application
/// services call this (never the aggregate internals directly). It validates the
/// state-machine edge, mutates <see cref="LiveChatSessionProfile"/>, appends a
/// <see cref="LiveChatHandoffAudit"/> row, and emits
/// <see cref="LiveChatHandoffChangedEto"/> + (on assign) the operator-assigned ETO.
/// </summary>
public class LiveChatHandoffManager : DomainService
{
    protected ICurrentUser CurrentUser => LazyServiceProvider.LazyGetRequiredService<ICurrentUser>();

    public virtual async Task<LiveChatSessionProfile> StartWaitingAsync(
        LiveChatSessionProfile profile,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        var occurredAt = Clock.Now;
        var fromMode = profile.HandoffMode;
        profile.ReturnToWaiting(LiveChatHandoffReason.NewSession, occurredAt);
        await RecordAuditAndEventAsync(profile, fromMode, HandoffMode.Waiting, LiveChatHandoffReason.NewSession, actorUserId, occurredAt);
        return profile;
    }

    public virtual async Task<LiveChatSessionProfile> AssignOperatorAsync(
        LiveChatSessionProfile profile,
        Guid operatorUserId,
        LiveChatHandoffReason reason = LiveChatHandoffReason.OperatorClaimed,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureNotClosed(profile);
        EnsureTransitionAllowed(profile, target: HandoffMode.Operator, newOperatorUserId: operatorUserId);

        var fromMode = profile.HandoffMode;
        var occurredAt = Clock.Now;
        profile.AssignToOperator(operatorUserId, reason, occurredAt);

        await RecordAuditAndEventAsync(profile, fromMode, HandoffMode.Operator, reason, actorUserId, occurredAt);
        profile.AddHandoffDistributedEvent(new LiveChatOperatorAssignedEto
        {
            Id = GuidGenerator.Create(),
            SessionProfileId = profile.Id,
            ChatSessionId = profile.ChatSessionId,
            TenantId = profile.TenantId,
            OperatorUserId = operatorUserId,
            Reason = reason,
            AssignedAt = occurredAt,
            OccurredAt = occurredAt
        });
        return profile;
    }

    public virtual async Task<LiveChatSessionProfile> TakeOverAsync(
        LiveChatSessionProfile profile,
        Guid operatorUserId,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        // Take over is an explicit operator claim while AI is active.
        return await AssignOperatorAsync(
            profile,
            operatorUserId,
            reason: LiveChatHandoffReason.OperatorTakeover,
            actorUserId: actorUserId,
            cancellationToken: cancellationToken);
    }

    public virtual async Task<LiveChatSessionProfile> GiveToAiAsync(
        LiveChatSessionProfile profile,
        Guid aiWorkspaceId,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureNotClosed(profile);
        EnsureTransitionAllowed(profile, target: HandoffMode.Ai);

        var fromMode = profile.HandoffMode;
        var occurredAt = Clock.Now;
        profile.GiveToAi(aiWorkspaceId, LiveChatHandoffReason.GivenToAi, occurredAt);

        await RecordAuditAndEventAsync(profile, fromMode, HandoffMode.Ai, LiveChatHandoffReason.GivenToAi, actorUserId, occurredAt);
        return profile;
    }

    public virtual async Task<LiveChatSessionProfile> ReturnToWaitingAsync(
        LiveChatSessionProfile profile,
        LiveChatHandoffReason reason = LiveChatHandoffReason.OperatorLeft,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureNotClosed(profile);
        if (profile.HandoffMode == HandoffMode.Waiting)
        {
            return profile; // already waiting — no-op
        }

        var fromMode = profile.HandoffMode;
        var occurredAt = Clock.Now;
        profile.ReturnToWaiting(reason, occurredAt);
        await RecordAuditAndEventAsync(profile, fromMode, HandoffMode.Waiting, reason, actorUserId, occurredAt);
        return profile;
    }

    public virtual async Task<LiveChatSessionProfile> CloseAsync(
        LiveChatSessionProfile profile,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        var fromMode = profile.HandoffMode;
        var occurredAt = Clock.Now;
        profile.Close(occurredAt);
        await RecordAuditAndEventAsync(profile, fromMode, HandoffMode.Waiting, LiveChatHandoffReason.SessionClosed, actorUserId, occurredAt);

        profile.AddHandoffDistributedEvent(new LiveChatSessionClosedEto
        {
            Id = GuidGenerator.Create(),
            SessionProfileId = profile.Id,
            ChatSessionId = profile.ChatSessionId,
            TenantId = profile.TenantId,
            ClosedAt = occurredAt,
            OccurredAt = occurredAt
        });
        return profile;
    }

    protected virtual Task RecordAuditAndEventAsync(
        LiveChatSessionProfile profile,
        HandoffMode fromMode,
        HandoffMode toMode,
        LiveChatHandoffReason reason,
        Guid? actorUserId,
        DateTime occurredAt)
    {
        profile.HandoffAudits.Add(new LiveChatHandoffAudit(
            GuidGenerator.Create(),
            profile.Id,
            fromMode,
            toMode,
            reason,
            actorUserId ?? CurrentUser?.Id,
            occurredAt,
            profile.TenantId));

        profile.AddHandoffDistributedEvent(new LiveChatHandoffChangedEto
        {
            Id = GuidGenerator.Create(),
            SessionProfileId = profile.Id,
            ChatSessionId = profile.ChatSessionId,
            InboxId = profile.InboxId,
            TenantId = profile.TenantId,
            PreviousMode = fromMode,
            CurrentMode = toMode,
            Reason = reason,
            OperatorUserId = profile.AssignedOperatorId,
            ChangedAt = occurredAt,
            OccurredAt = occurredAt
        });

        return Task.CompletedTask;
    }

    protected static void EnsureNotClosed(LiveChatSessionProfile profile)
    {
        if (profile.ClosedAt != null)
        {
            throw new BusinessException(LiveChatErrorCodes.SessionAlreadyClosed);
        }
    }

    /// <summary>
    /// Enforces the valid state-machine edges. Operator and AI are mutually exclusive
    /// (the aggregate clears the opposite owner on entry, but we also reject no-op
    /// self-transitions that would otherwise masquerade as a handoff).
    /// </summary>
    protected static void EnsureTransitionAllowed(
        LiveChatSessionProfile profile,
        HandoffMode target,
        Guid? newOperatorUserId = null)
    {
        if (profile.HandoffMode != target)
        {
            return;
        }

        if (target == HandoffMode.Operator &&
            newOperatorUserId is Guid operatorId &&
            operatorId != Guid.Empty &&
            profile.AssignedOperatorId != operatorId)
        {
            return;
        }

        throw new BusinessException(LiveChatErrorCodes.InvalidHandoffTransition)
            .WithData("From", profile.HandoffMode)
            .WithData("To", target);
    }
}
