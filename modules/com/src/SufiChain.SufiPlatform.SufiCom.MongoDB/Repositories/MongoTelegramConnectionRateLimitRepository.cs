using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.MongoDB.Repositories;

public class MongoTelegramConnectionRateLimitRepository :
    MongoDbRepository<SufiComMongoDbContext, TelegramConnectionRateLimit, Guid>,
    ITelegramConnectionRateLimitRepository
{
    public MongoTelegramConnectionRateLimitRepository(IMongoDbContextProvider<SufiComMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TelegramConnectionRateLimit> GetOrCreateForDateAsync(
        Guid connectionId,
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var utcDate = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        var collection = await GetCollectionAsync();

        var existing = await collection
            .Find(x => x.ConnectionId == connectionId && x.Date == utcDate)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));

        if (existing != null)
        {
            return existing;
        }

        var row = new TelegramConnectionRateLimit(Guid.NewGuid(), GetCurrentTenantId(), connectionId, utcDate);
        return await InsertAsync(row, autoSave: true, cancellationToken: GetCancellationToken(cancellationToken));
    }

    private Guid? GetCurrentTenantId() => CurrentTenant.Id;
}
