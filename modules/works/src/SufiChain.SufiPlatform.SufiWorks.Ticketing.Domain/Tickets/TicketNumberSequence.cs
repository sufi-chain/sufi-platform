using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Per-tenant concurrency-safe counter used to generate ticket numbers.
/// One row per tenant. Increment is performed via an atomic repository update
/// with a retry on concurrency conflict.
/// </summary>
public class TicketNumberSequence : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public long LastNumber { get; protected set; }

    protected TicketNumberSequence()
    {
    }

    public TicketNumberSequence(Guid id, Guid? tenantId, long startValue)
        : base(id)
    {
        TenantId = tenantId;
        LastNumber = startValue;
    }

    /// <summary>
    /// Advances the sequence and returns the new number. The repository is
    /// expected to persist this under an atomic update with optimistic retry.
    /// </summary>
    public virtual long GetNextNumber()
    {
        LastNumber++;
        return LastNumber;
    }
}
