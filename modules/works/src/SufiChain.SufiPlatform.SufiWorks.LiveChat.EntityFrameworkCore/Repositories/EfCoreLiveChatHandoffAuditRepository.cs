using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore.Repositories;

public class EfCoreLiveChatHandoffAuditRepository :
    EfCoreRepository<ILiveChatDbContext, LiveChatHandoffAudit, Guid>,
    ILiveChatHandoffAuditRepository
{
    public EfCoreLiveChatHandoffAuditRepository(IDbContextProvider<ILiveChatDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<LiveChatHandoffAudit>> GetBySessionAsync(
        Guid sessionProfileId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.SessionProfileId == sessionProfileId)
            .OrderBy(x => x.OccurredAt)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
