using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare;

public class EfCoreHooshvarePlaygroundSessionStateRepository :
    EfCoreRepository<IAIHooshvareDbContext, HooshvarePlaygroundSessionState, Guid>,
    IHooshvarePlaygroundSessionStateRepository
{
    public EfCoreHooshvarePlaygroundSessionStateRepository(
        IDbContextProvider<IAIHooshvareDbContext> dbContextProvider)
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
