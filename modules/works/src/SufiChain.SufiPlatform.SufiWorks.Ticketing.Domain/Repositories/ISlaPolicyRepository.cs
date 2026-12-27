using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface ISlaPolicyRepository : IRepository<SlaPolicy, Guid>
{
    /// <summary>
    /// Most specific active policy for the priority/scope: prefers project+category match,
    /// then project-only, then tenant-wide. Returns null when none configured.
    /// </summary>
    Task<SlaPolicy?> FindBestAsync(
        TicketPriority priority,
        Guid? projectId,
        Guid? categoryId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default);

    Task<List<SlaPolicy>> GetActiveListAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
}
