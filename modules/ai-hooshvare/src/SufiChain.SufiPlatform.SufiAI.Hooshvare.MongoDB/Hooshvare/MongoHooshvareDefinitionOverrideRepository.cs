using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare;

public class MongoHooshvareDefinitionOverrideRepository :
    MongoDbRepository<IAIHooshvareMongoDbContext, HooshvareDefinitionOverride, Guid>,
    IHooshvareDefinitionOverrideRepository
{
    public MongoHooshvareDefinitionOverrideRepository(
        IMongoDbContextProvider<IAIHooshvareMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HooshvareDefinitionOverride?> FindByHooshvareAsync(
        Guid hooshvareId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(
                x => x.HooshvareId == hooshvareId,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task HardDeleteByHooshvareAsync(
        Guid hooshvareId,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<ISoftDelete>())
        using (DataFilter.Disable<IMultiTenant>())
        {
            var collection = await GetCollectionAsync();
            var filter = Builders<HooshvareDefinitionOverride>.Filter.And(
                Builders<HooshvareDefinitionOverride>.Filter.Eq(x => x.HooshvareId, hooshvareId),
                Builders<HooshvareDefinitionOverride>.Filter.Eq(x => x.TenantId, tenantId));
            await collection.DeleteOneAsync(
                filter,
                cancellationToken: GetCancellationToken(cancellationToken));
        }
    }
}
