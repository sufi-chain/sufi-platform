using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;

/// <summary>
/// First-response and resolution targets (in working minutes) for a single <see cref="TicketPriority"/>.
/// Owned by <see cref="SlaPolicy"/>.
/// </summary>
public class SlaTarget : Entity<Guid>
{
    public Guid SlaPolicyId { get; protected set; }
    public TicketPriority Priority { get; protected set; }
    public int ResponseMinutes { get; protected set; }
    public int ResolutionMinutes { get; protected set; }

    protected SlaTarget()
    {
    }

    public SlaTarget(Guid id, Guid slaPolicyId, TicketPriority priority, int responseMinutes, int resolutionMinutes)
        : base(id)
    {
        SlaPolicyId = slaPolicyId;
        Priority = priority;
        ResponseMinutes = responseMinutes > 0 ? responseMinutes : 0;
        ResolutionMinutes = resolutionMinutes > 0 ? resolutionMinutes : 0;
    }

    public virtual void SetDurations(int responseMinutes, int resolutionMinutes)
    {
        ResponseMinutes = responseMinutes > 0 ? responseMinutes : 0;
        ResolutionMinutes = resolutionMinutes > 0 ? resolutionMinutes : 0;
    }
}
