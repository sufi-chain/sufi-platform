using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore.Repositories;

public class EfCoreOperatorPresenceRepository :
    EfCoreRepository<ILiveChatDbContext, OperatorPresence, Guid>,
    IOperatorPresenceRepository
{
    public EfCoreOperatorPresenceRepository(IDbContextProvider<ILiveChatDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<OperatorPresence?> FindByOperatorAsync(
        Guid operatorUserId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(x => x.OperatorUserId == operatorUserId, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<OperatorPresence>> GetByOperatorsAsync(
        List<Guid> operatorUserIds,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        if (operatorUserIds is null || operatorUserIds.Count == 0)
        {
            return new List<OperatorPresence>();
        }

        return await (await GetQueryableAsync())
            .Where(x => operatorUserIds.Contains(x.OperatorUserId))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<OperatorPresence>> GetPotentiallyOnlineAsync(
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.Status != LiveChatOperatorPresenceStatus.Offline)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
