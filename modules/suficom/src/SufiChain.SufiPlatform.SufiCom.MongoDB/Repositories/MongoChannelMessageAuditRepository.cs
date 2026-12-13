using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.MongoDB.Repositories;

public class MongoChannelMessageAuditRepository :
    MongoDbRepository<SufiComMongoDbContext, ChannelMessageAudit, Guid>,
    IChannelMessageAuditRepository
{
    public MongoChannelMessageAuditRepository(IMongoDbContextProvider<SufiComMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<int> DeleteOlderThanAsync(
        DateTime olderThan,
        int batchSize = ChannelMessageAuditConsts.DefaultCleanupBatchSize,
        CancellationToken cancellationToken = default)
    {
        var totalDeleted = 0;

        while (true)
        {
            var collection = await GetCollectionAsync(GetCancellationToken(cancellationToken));
            var ids = await collection
                .Find(x => x.CreationTime < olderThan)
                .SortBy(x => x.CreationTime)
                .Limit(batchSize)
                .Project(x => x.Id)
                .ToListAsync(GetCancellationToken(cancellationToken));

            if (ids.Count == 0)
            {
                break;
            }

            var result = await collection.DeleteManyAsync(
                x => ids.Contains(x.Id),
                GetCancellationToken(cancellationToken));

            totalDeleted += (int)result.DeletedCount;

            if (ids.Count < batchSize)
            {
                break;
            }
        }

        return totalDeleted;
    }
}
