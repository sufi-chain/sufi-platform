using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCMS.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public class MongoRobotsTxtRepository : MongoDbRepository<ICMSMongoDbContext, RobotsTxt, Guid>, IRobotsTxtRepository
{
    public MongoRobotsTxtRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<RobotsTxt?> GetAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetCollectionAsync(cancellationToken)).Find(x => x.TenantId == tenantId && !x.IsDeleted).FirstOrDefaultAsync(cancellationToken);
    }
}
