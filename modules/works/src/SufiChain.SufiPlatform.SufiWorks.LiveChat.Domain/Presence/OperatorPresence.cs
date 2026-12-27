using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;

/// <summary>
/// Per-operator presence record. One row per user per tenant. Heartbeat staleness is
/// computed on read (<see cref="EffectiveStatus"/> using
/// <see cref="LiveChatConsts.PresenceOfflineTimeoutSeconds"/>); a background sweep may
/// also force <see cref="LiveChatOperatorPresenceStatus.Offline"/>. Reuses the Ticketing
/// <c>AgentStatus</c> pattern without coupling modules or sharing tables.
/// </summary>
public class OperatorPresence : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid OperatorUserId { get; protected set; }
    public LiveChatOperatorPresenceStatus Status { get; protected set; } = LiveChatOperatorPresenceStatus.Offline;
    public DateTime LastHeartbeatAt { get; protected set; }

    protected OperatorPresence()
    {
    }

    public OperatorPresence(Guid id, Guid operatorUserId, Guid? tenantId)
        : base(id)
    {
        OperatorUserId = operatorUserId;
        TenantId = tenantId;
        Status = LiveChatOperatorPresenceStatus.Offline;
        LastHeartbeatAt = DateTime.UtcNow;
    }

    public virtual void SetStatus(LiveChatOperatorPresenceStatus status, DateTime occurredAt)
    {
        Status = status;
        LastHeartbeatAt = occurredAt;
    }

    public virtual void Heartbeat(DateTime occurredAt)
    {
        // A heartbeat proves the console is open. It must not undo an explicit Offline
        // (or Away) choice. Staleness is applied in EffectiveStatus.
        LastHeartbeatAt = occurredAt;
    }

    /// <summary>Effective status treating a stale heartbeat as Offline.</summary>
    public virtual LiveChatOperatorPresenceStatus EffectiveStatus(DateTime now)
    {
        if (Status == LiveChatOperatorPresenceStatus.Offline)
        {
            return LiveChatOperatorPresenceStatus.Offline;
        }

        return (now - LastHeartbeatAt).TotalSeconds > LiveChatConsts.PresenceOfflineTimeoutSeconds
            ? LiveChatOperatorPresenceStatus.Offline
            : Status;
    }

    public virtual bool IsEffectiveOnline(DateTime now)
        => EffectiveStatus(now) == LiveChatOperatorPresenceStatus.Online;
}
