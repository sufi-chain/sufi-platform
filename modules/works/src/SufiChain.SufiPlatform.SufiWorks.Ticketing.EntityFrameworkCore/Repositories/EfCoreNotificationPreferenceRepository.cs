using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreNotificationPreferenceRepository :
    EfCoreRepository<ITicketingDbContext, NotificationPreference, Guid>,
    INotificationPreferenceRepository
{
    public EfCoreNotificationPreferenceRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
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
        return await (await GetQueryableAsync())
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
