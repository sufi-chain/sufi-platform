using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.MongoDB.Repositories;

public class MongoInboxNotificationRepository :
    MongoDbRepository<SufiComMongoDbContext, InboxNotification, Guid>,
    IInboxNotificationRepository
{
    public MongoInboxNotificationRepository(IMongoDbContextProvider<SufiComMongoDbContext> dbContextProvider)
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
        var queryable = await GetQueryableAsync();
        return await queryable
            .Where(x => x.UserId == userId && !x.IsRead)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<bool> ExistsAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var queryable = await GetQueryableAsync();
        return await queryable.AnyAsync(
            notification => notification.NotificationId == notificationId &&
                            notification.UserId == userId,
            GetCancellationToken(cancellationToken));
    }

    public virtual async Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var collection = await GetCollectionAsync(GetCancellationToken(cancellationToken));
        var update = Builders<InboxNotification>.Update
            .Set(x => x.IsRead, true)
            .Set(x => x.ReadTime, DateTime.UtcNow);

        await collection.UpdateManyAsync(
            x => x.UserId == userId && !x.IsRead,
            update,
            cancellationToken: GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> DeleteOldAsync(
        DateTime olderThan,
        CancellationToken cancellationToken = default)
    {
        var collection = await GetCollectionAsync(GetCancellationToken(cancellationToken));
        var result = await collection.DeleteManyAsync(
            x => x.CreationTime < olderThan,
            GetCancellationToken(cancellationToken));
        return (int)result.DeletedCount;
    }

    protected virtual async Task<IQueryable<InboxNotification>> BuildQueryAsync(
        InboxNotificationSearchCriteria criteria)
    {
        var queryable = await GetQueryableAsync();

        return queryable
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
