using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface ITicketNumberSequenceRepository : IRepository<TicketNumberSequence, Guid>
{
    /// <summary>
    /// Atomically reserves and returns the next ticket number for the current tenant,
    /// creating the sequence row on first use with the configured start value.
    /// Implementations must be safe under concurrent callers (optimistic retry).
    /// </summary>
    Task<long> GetNextNumberAsync(Guid? tenantId, long startValue, CancellationToken cancellationToken = default);
}
