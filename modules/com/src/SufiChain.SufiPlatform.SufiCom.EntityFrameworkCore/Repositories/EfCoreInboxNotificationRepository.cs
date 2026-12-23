using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore.Repositories;

public class EfCoreInboxNotificationRepository :
    EfCoreRepository<ISufiComDbContext, InboxNotification, Guid>,
    IInboxNotificationRepository
{
    public EfCoreInboxNotificationRepository(IDbContextProvider<ISufiComDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<InboxNotification>> GetPagedByUserAsync(
        InboxNotificationSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildQueryAsync(criteria);

        return await query
            .OrderBy(x => x.IsRead)
            .ThenByDescending(x => x.CreationTime)
            .Skip(criteria.SkipCount)
            .Take(criteria.MaxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountByUserAsync(
        InboxNotificationSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildQueryAsync(criteria);
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .Where(x => x.UserId == userId && !x.IsRead)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<bool> ExistsAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet.AnyAsync(
            notification => notification.NotificationId == notificationId &&
                            notification.UserId == userId,
            GetCancellationToken(cancellationToken));
    }

    public virtual async Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var now = DateTime.UtcNow;

        await dbSet
            .Where(x => x.UserId == userId && !x.IsRead)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.IsRead, true)
                    .SetProperty(x => x.ReadTime, now),
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> DeleteOldAsync(
        DateTime olderThan,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .Where(x => x.CreationTime < olderThan)
            .ExecuteDeleteAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual async Task<IQueryable<InboxNotification>> BuildQueryAsync(
        InboxNotificationSearchCriteria criteria)
    {
        var dbSet = await GetDbSetAsync();

        return dbSet
            .Where(x => x.UserId == criteria.UserId)
            .WhereIf(criteria.OnlyUnread, x => !x.IsRead)
            .WhereIf(!criteria.Category.IsNullOrWhiteSpace(), x => x.Category == criteria.Category)
            .WhereIf(criteria.Severity.HasValue, x => x.Severity == criteria.Severity!.Value)
            .WhereIf(
                !criteria.Filter.IsNullOrWhiteSpace(),
                x => x.Title.Contains(criteria.Filter!) ||
                     (x.Body != null && x.Body.Contains(criteria.Filter!)));
    }
}
