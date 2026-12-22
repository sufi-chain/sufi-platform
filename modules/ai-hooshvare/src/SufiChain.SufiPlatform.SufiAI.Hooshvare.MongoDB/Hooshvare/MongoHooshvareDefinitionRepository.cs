using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare;

public class MongoHooshvareDefinitionRepository :
    MongoDbRepository<IAIHooshvareMongoDbContext, HooshvareDefinition, Guid>,
    IHooshvareDefinitionRepository
{
    public MongoHooshvareDefinitionRepository(IMongoDbContextProvider<IAIHooshvareMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HooshvareDefinition?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        using (DataFilter.Disable<ISoftDelete>())
        {
            var collection = await GetCollectionAsync();
            return await collection.AsQueryable()
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }
    }

    public virtual async Task<HooshvareDefinition?> FindByKeyAsync(
        string key,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key));

        using (DataFilter.Disable<IMultiTenant>())
        using (DataFilter.Disable<ISoftDelete>())
        {
            var collection = await GetCollectionAsync();
            var query = collection.AsQueryable().Where(x => x.Key == key);
            query = tenantId.HasValue
                ? query.Where(x => x.TenantId == tenantId.Value)
                : query.Where(x => x.TenantId == null);
            // Soft-delete unique keys can leave a deleted row beside a live replacement.
            return await query
                .OrderBy(x => x.IsDeleted)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }

    public virtual async Task HardDeleteByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var normalizedIds = ids.Distinct().ToList();
        if (normalizedIds.Count == 0)
        {
            return;
        }

        using (DataFilter.Disable<IMultiTenant>())
        using (DataFilter.Disable<ISoftDelete>())
        {
            var collection = await GetCollectionAsync();
            await collection.DeleteManyAsync(
                Builders<HooshvareDefinition>.Filter.In(x => x.Id, normalizedIds),
                cancellationToken);
        }
    }
}
