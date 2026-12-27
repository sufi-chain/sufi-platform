using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public class MongoWorkQueueRepository :
    MongoDbRepository<ITicketingMongoDbContext, WorkQueue, Guid>,
    IWorkQueueRepository
{
    public MongoWorkQueueRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<WorkQueue?> FindForRouteAsync(
        Guid organizationUnitId,
        Guid? projectId,
        Guid? categoryId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var queues = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.IsActive && x.OrganizationUnitId == organizationUnitId)
            .ToListAsync(GetCancellationToken(cancellationToken));

        return queues
            .Select(q => new { Queue = q, Score = GetSpecificityScore(q, projectId, categoryId) })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Queue.Name)
            .Select(x => x.Queue)
            .FirstOrDefault();
    }

    public virtual async Task<List<WorkQueue>> GetListByOrganizationUnitAsync(
        Guid organizationUnitId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.OrganizationUnitId == organizationUnitId)
            .OrderBy(x => x.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual int GetSpecificityScore(WorkQueue queue, Guid? projectId, Guid? categoryId)
    {
        if (queue.ProjectId != null && queue.CategoryId != null)
        {
            return queue.ProjectId == projectId && queue.CategoryId == categoryId ? 3 : 0;
        }

        if (queue.ProjectId != null && queue.CategoryId == null)
        {
            return queue.ProjectId == projectId ? 2 : 0;
        }

        if (queue.ProjectId == null && queue.CategoryId == null)
        {
            return 1;
        }

        return 0;
    }
}
