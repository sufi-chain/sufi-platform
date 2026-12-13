using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.MongoDB.Repositories;

public class MongoTelegramConnectionRepository :
    MongoDbRepository<SufiComMongoDbContext, TelegramConnection, Guid>,
    ITelegramConnectionRepository
{
    public MongoTelegramConnectionRepository(IMongoDbContextProvider<SufiComMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<TelegramConnection>> GetListByTenantAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        var queryable = await GetQueryableAsync();
        return await queryable
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TelegramConnection?> GetDefaultOutboundAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        var queryable = await GetQueryableAsync();
        return await queryable
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId && x.IsDefaultOutbound,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<TelegramConnection?> FindByForeignSessionKeyAsync(
        string foreignSessionKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(foreignSessionKey))
        {
            return null;
        }

        var queryable = await GetQueryableAsync();
        return await queryable
            .FirstOrDefaultAsync(
                x => x.ForeignSessionKey == foreignSessionKey,
                GetCancellationToken(cancellationToken));
    }
}
