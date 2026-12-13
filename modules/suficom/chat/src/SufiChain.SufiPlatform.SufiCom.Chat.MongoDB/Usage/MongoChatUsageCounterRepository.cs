using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.Guids;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

public class MongoChatUsageCounterRepository : MongoDbRepository<ChatMongoDbContext, ChatUsageCounter, Guid>, IChatUsageCounterRepository
{
    protected new IGuidGenerator GuidGenerator { get; }

    public MongoChatUsageCounterRepository(
        IMongoDbContextProvider<ChatMongoDbContext> dbContextProvider,
        IGuidGenerator guidGenerator)
        : base(dbContextProvider)
    {
        GuidGenerator = guidGenerator;
    }

    public virtual async Task<long> GetCountAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.TenantId == tenantId && x.CounterKey == counterKey && x.Period == period && x.PeriodStart == periodStart)
            .Select(x => x.Count)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetTokenCountAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.TenantId == tenantId && x.CounterKey == counterKey && x.Period == period && x.PeriodStart == periodStart)
            .Select(x => x.TokenCount)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task IncrementAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        DateTime periodEnd,
        long count = 1,
        long tokenCount = 0,
        CancellationToken cancellationToken = default,
        bool joinAmbientUnitOfWork = false)
    {
        _ = joinAmbientUnitOfWork;
        var cancellation = GetCancellationToken(cancellationToken);
        var collection = (await GetDbContextAsync()).UsageCounters;
        var filter = Builders<ChatUsageCounter>.Filter.Where(x =>
            x.TenantId == tenantId &&
            x.CounterKey == counterKey &&
            x.Period == period &&
            x.PeriodStart == periodStart);
        var update = Builders<ChatUsageCounter>.Update
            .Inc(x => x.Count, count)
            .Inc(x => x.TokenCount, tokenCount);
        var updated = await collection.UpdateOneAsync(filter, update, cancellationToken: cancellation);
        if (updated.MatchedCount > 0)
        {
            return;
        }

        var counter = new ChatUsageCounter(GuidGenerator.Create(), tenantId, counterKey, period, periodStart, periodEnd);
        counter.Increment(count, tokenCount);
        try
        {
            await InsertAsync(counter, autoSave: true, cancellationToken: cancellation);
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            await collection.UpdateOneAsync(filter, update, cancellationToken: cancellation);
        }
    }

    public virtual async Task<bool> InsertChargeAsync(
        Guid? tenantId,
        string chargeKey,
        CancellationToken cancellationToken = default)
    {
        var cancellation = GetCancellationToken(cancellationToken);
        var exists = await (await GetQueryableAsync()).AnyAsync(
            x => x.TenantId == tenantId &&
                 x.CounterKey == chargeKey &&
                 x.Period == ChatUsageCounterPeriod.Session &&
                 x.PeriodStart == DateTime.MinValue,
            cancellation);
        if (exists)
        {
            return false;
        }

        var counter = new ChatUsageCounter(
            GuidGenerator.Create(),
            tenantId,
            chargeKey,
            ChatUsageCounterPeriod.Session,
            DateTime.MinValue,
            DateTime.MaxValue);
        counter.Increment(1, 0);
        try
        {
            await InsertAsync(counter, autoSave: true, cancellationToken: cancellation);
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }
}
