using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

/// <summary>
/// Per-agent presence record. One row per user per tenant. Heartbeat staleness is
/// computed on read (see <see cref="TicketingConsts.AgentHeartbeatTimeoutSeconds"/>);
/// a background sweep may also force <see cref="AgentPresenceStatus.Offline"/>.
/// </summary>
public class AgentStatus : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid UserId { get; protected set; }
    public AgentPresenceStatus Status { get; protected set; } = AgentPresenceStatus.Offline;
    public DateTime LastHeartbeatAt { get; protected set; }

    protected AgentStatus()
    {
    }

    public AgentStatus(Guid id, Guid userId, Guid? tenantId)
        : base(id)
    {
        UserId = userId;
        TenantId = tenantId;
        Status = AgentPresenceStatus.Offline;
        LastHeartbeatAt = DateTime.UtcNow;
    }

    public virtual void SetStatus(AgentPresenceStatus status, DateTime occurredAt)
    {
        Status = status;
        LastHeartbeatAt = occurredAt;
    }

    public virtual void Heartbeat(DateTime occurredAt)
    {
        LastHeartbeatAt = occurredAt;
    }

    /// <summary>Effective status treating a stale heartbeat as Offline.</summary>
    public virtual AgentPresenceStatus EffectiveStatus(DateTime now)
    {
        if (Status == AgentPresenceStatus.Offline)
        {
            return AgentPresenceStatus.Offline;
        }

        return (now - LastHeartbeatAt).TotalSeconds > TicketingConsts.AgentHeartbeatTimeoutSeconds
            ? AgentPresenceStatus.Offline
            : Status;
    }
}
