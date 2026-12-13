using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare;

public class MongoHooshvarePlaygroundSessionStateRepository :
    MongoDbRepository<IAIHooshvareMongoDbContext, HooshvarePlaygroundSessionState, Guid>,
    IHooshvarePlaygroundSessionStateRepository
{
    public MongoHooshvarePlaygroundSessionStateRepository(
        IMongoDbContextProvider<IAIHooshvareMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HooshvarePlaygroundSessionState?> FindBySessionAsync(
        Guid chatSessionId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(
                x => x.ChatSessionId == chatSessionId && x.OwnerUserId == ownerUserId,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<HooshvarePlaygroundSessionState>> GetListAsync(
        Guid hooshvareId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.HooshvareId == hooshvareId && x.OwnerUserId == ownerUserId)
            .OrderByDescending(x => x.LastModificationTime ?? x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
