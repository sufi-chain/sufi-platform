using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public interface IHooshvarePlaygroundSessionStateRepository :
    IRepository<HooshvarePlaygroundSessionState, Guid>
{
    Task<HooshvarePlaygroundSessionState?> FindBySessionAsync(
        Guid chatSessionId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default);

    Task<List<HooshvarePlaygroundSessionState>> GetListAsync(
        Guid hooshvareId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default);
}
