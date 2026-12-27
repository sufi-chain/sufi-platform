using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public class MongoNotificationPreferenceRepository :
    MongoDbRepository<ITicketingMongoDbContext, NotificationPreference, Guid>,
    INotificationPreferenceRepository
{
    public MongoNotificationPreferenceRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<NotificationPreference>> GetListAsync(
        Guid? tenantId,
        Guid? projectId,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();

        query = query.Where(x => x.TenantId == tenantId);

        if (projectId.HasValue)
        {
            query = query.Where(x => x.ProjectId == projectId.Value);
        }
        else
        {
            query = query.Where(x => x.ProjectId == null);
        }

        return await query
            .OrderBy(x => x.EventName)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<NotificationPreference?> FindAsync(
        Guid? tenantId,
        Guid? projectId,
        string eventName,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.TenantId == tenantId && x.ProjectId == projectId && x.EventName == eventName)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task DeleteByScopeAsync(
        Guid? tenantId,
        Guid? projectId,
        CancellationToken cancellationToken = default)
    {
        var items = await GetListAsync(tenantId, projectId, cancellationToken);
        await DeleteManyAsync(items, cancellationToken: cancellationToken);
    }
}
