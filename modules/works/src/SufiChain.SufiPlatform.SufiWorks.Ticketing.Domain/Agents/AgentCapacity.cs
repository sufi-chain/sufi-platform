using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

/// <summary>
/// Optional per-agent capacity override (max concurrent open tickets).
/// When absent, <see cref="TicketingConsts.DefaultAgentCapacity"/> is used.
/// </summary>
public class AgentCapacity : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid UserId { get; protected set; }
    public int MaxOpenTickets { get; protected set; }

    protected AgentCapacity()
    {
    }

    public AgentCapacity(Guid id, Guid userId, int maxOpenTickets, Guid? tenantId)
        : base(id)
    {
        UserId = userId;
        MaxOpenTickets = maxOpenTickets > 0 ? maxOpenTickets : TicketingConsts.DefaultAgentCapacity;
        TenantId = tenantId;
    }

    public virtual void SetMaxOpenTickets(int maxOpenTickets)
    {
        MaxOpenTickets = maxOpenTickets > 0 ? maxOpenTickets : TicketingConsts.DefaultAgentCapacity;
    }
}
