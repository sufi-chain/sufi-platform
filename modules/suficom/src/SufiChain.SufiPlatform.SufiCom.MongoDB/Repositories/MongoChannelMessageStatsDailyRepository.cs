using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.MongoDB;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.Guids;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.MongoDB.Repositories;

public class MongoChannelMessageStatsDailyRepository :
    MongoDbRepository<SufiComMongoDbContext, ChannelMessageStatsDaily, Guid>,
    IChannelMessageStatsDailyRepository
{
    protected new IGuidGenerator GuidGenerator { get; }

    public MongoChannelMessageStatsDailyRepository(
        IMongoDbContextProvider<SufiComMongoDbContext> dbContextProvider,
        IGuidGenerator guidGenerator)
        : base(dbContextProvider)
    {
        GuidGenerator = guidGenerator;
    }

    public virtual async Task IncrementAsync(
        Guid? tenantId,
        DateTime statDate,
        NotificationChannels channel,
        ChannelMessageStatsDelta delta,
        CancellationToken cancellationToken = default)
    {
        var normalizedDate = statDate.Date;
        var collection = await GetCollectionAsync(GetCancellationToken(cancellationToken));
        var existing = await collection
            .Find(x => x.TenantId == tenantId && x.StatDate == normalizedDate && x.Channel == channel)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));

        if (existing == null)
        {
            var bucket = new ChannelMessageStatsDaily(GuidGenerator.Create(), tenantId, normalizedDate, channel);
            bucket.Increment(delta);
            await collection.InsertOneAsync(bucket, cancellationToken: GetCancellationToken(cancellationToken));
            return;
        }

        existing.Increment(delta);
        await collection.ReplaceOneAsync(
            x => x.Id == existing.Id,
            existing,
            cancellationToken: GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ChannelMessageStatsSummary>> SumByChannelAsync(
        Guid? tenantId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default)
    {
        var queryable = await GetQueryableAsync();
        var query = queryable.AsQueryable();

        if (tenantId.HasValue)
        {
            query = query.Where(x => x.TenantId == tenantId);
        }

        if (startDate.HasValue)
        {
            query = query.Where(x => x.StatDate >= startDate.Value.Date);
        }

        if (endDate.HasValue)
        {
            query = query.Where(x => x.StatDate < endDate.Value.Date);
        }

        return query
            .GroupBy(x => x.Channel)
            .Select(g => new ChannelMessageStatsSummary
            {
                Channel = g.Key,
                SentCount = g.Sum(x => x.SentCount),
                DeliveredCount = g.Sum(x => x.DeliveredCount),
                FailedCount = g.Sum(x => x.FailedCount),
                SkippedCount = g.Sum(x => x.SkippedCount)
            })
            .ToList();
    }
}
