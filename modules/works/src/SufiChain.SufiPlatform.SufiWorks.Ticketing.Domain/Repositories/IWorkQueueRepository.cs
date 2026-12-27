using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface IWorkQueueRepository : IRepository<WorkQueue, Guid>
{
    /// <summary>
    /// Finds the most specific active queue for the given OU matching the optional
    /// project/category (prefers a queue scoped to the exact project+category, then
    /// project-only, then OU-wide). Returns null when none configured.
    /// </summary>
    Task<WorkQueue?> FindForRouteAsync(
        Guid organizationUnitId,
        Guid? projectId,
        Guid? categoryId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default);

    Task<List<WorkQueue>> GetListByOrganizationUnitAsync(Guid organizationUnitId, CancellationToken cancellationToken = default);
}
