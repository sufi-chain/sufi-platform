using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface IProjectTicketNumberSequenceRepository : IRepository<ProjectTicketNumberSequence, Guid>
{
    /// <summary>
    /// Reserves the next number for one project, creating the row at zero on first use
    /// so the first ticket is 1.
    /// </summary>
    Task<long> GetNextNumberAsync(Guid? tenantId, Guid projectId, CancellationToken cancellationToken = default);
}
