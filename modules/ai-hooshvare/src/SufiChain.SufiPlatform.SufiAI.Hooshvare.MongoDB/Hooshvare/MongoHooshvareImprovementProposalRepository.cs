using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare;

public class MongoHooshvareImprovementProposalRepository :
    MongoDbRepository<IAIHooshvareMongoDbContext, HooshvareImprovementProposal, Guid>,
    IHooshvareImprovementProposalRepository
{
    public MongoHooshvareImprovementProposalRepository(
        IMongoDbContextProvider<IAIHooshvareMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HooshvareImprovementProposal?> FindByIdAsync(
        Guid id,
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(
                x => x.Id == id && x.OwnerUserId == ownerUserId,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<HooshvareImprovementProposal>> GetListAsync(
        Guid chatSessionId,
        Guid hooshvareId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x =>
                x.ChatSessionId == chatSessionId &&
                x.HooshvareId == hooshvareId &&
                x.OwnerUserId == ownerUserId)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
