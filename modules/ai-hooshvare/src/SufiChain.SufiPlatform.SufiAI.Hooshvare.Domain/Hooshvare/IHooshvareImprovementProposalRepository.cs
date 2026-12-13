using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public interface IHooshvareImprovementProposalRepository :
    IRepository<HooshvareImprovementProposal, Guid>
{
    Task<HooshvareImprovementProposal?> FindByIdAsync(
        Guid id,
        Guid ownerUserId,
        CancellationToken cancellationToken = default);

    Task<List<HooshvareImprovementProposal>> GetListAsync(
        Guid chatSessionId,
        Guid hooshvareId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default);
}
