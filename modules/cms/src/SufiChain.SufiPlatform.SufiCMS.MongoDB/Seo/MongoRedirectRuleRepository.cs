using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCMS.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public class MongoRedirectRuleRepository : MongoDbRepository<ICMSMongoDbContext, RedirectRule, Guid>, IRedirectRuleRepository
{
    public MongoRedirectRuleRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<RedirectRule?> FindByFromPathAsync(string fromPath, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetCollectionAsync(cancellationToken)).Find(x => x.FromPath == fromPath && x.TenantId == tenantId && !x.IsDeleted).FirstOrDefaultAsync(cancellationToken);
    }

    public virtual async Task<List<RedirectRule>> GetActiveListAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        var filter = Builders<RedirectRule>.Filter.Eq(x => x.TenantId, tenantId)
            & Builders<RedirectRule>.Filter.Eq(x => x.IsActive, true)
            & Builders<RedirectRule>.Filter.Eq(x => x.IsDeleted, false);
        return await (await GetCollectionAsync(cancellationToken)).Find(filter).ToListAsync(cancellationToken);
    }
}
