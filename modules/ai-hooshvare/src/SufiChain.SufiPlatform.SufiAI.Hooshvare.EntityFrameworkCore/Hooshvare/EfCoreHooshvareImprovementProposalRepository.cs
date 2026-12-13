using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare;

public class EfCoreHooshvareImprovementProposalRepository :
    EfCoreRepository<IAIHooshvareDbContext, HooshvareImprovementProposal, Guid>,
    IHooshvareImprovementProposalRepository
{
    public EfCoreHooshvareImprovementProposalRepository(
        IDbContextProvider<IAIHooshvareDbContext> dbContextProvider)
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
