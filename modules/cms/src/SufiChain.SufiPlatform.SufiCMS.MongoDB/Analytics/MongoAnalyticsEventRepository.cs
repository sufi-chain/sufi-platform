using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCMS.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCMS.Analytics;

public class MongoAnalyticsEventRepository : MongoDbRepository<ICMSMongoDbContext, AnalyticsEvent, Guid>, IAnalyticsEventRepository
{
    public MongoAnalyticsEventRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<AnalyticsEvent>> GetListAsync(DateTime? from = null, DateTime? to = null, string? route = null, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        var filter = Builders<AnalyticsEvent>.Filter.Eq(x => x.TenantId, tenantId);
        if (from.HasValue)
        {
            filter &= Builders<AnalyticsEvent>.Filter.Gte(x => x.OccurredAt, from.Value);
        }
        if (to.HasValue)
        {
            filter &= Builders<AnalyticsEvent>.Filter.Lte(x => x.OccurredAt, to.Value);
        }
        if (!string.IsNullOrWhiteSpace(route))
        {
            filter &= Builders<AnalyticsEvent>.Filter.Eq(x => x.Route, NormalizeRoute(route));
        }

        return await (await GetCollectionAsync(cancellationToken)).Find(filter).SortByDescending(x => x.OccurredAt).ToListAsync(cancellationToken);
    }

    protected virtual string NormalizeRoute(string route) => route.StartsWith('/') ? route : "/" + route;
}
