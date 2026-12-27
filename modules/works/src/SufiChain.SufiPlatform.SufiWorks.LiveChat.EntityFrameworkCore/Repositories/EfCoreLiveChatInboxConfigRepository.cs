using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore.Repositories;

public class EfCoreLiveChatInboxConfigRepository :
    EfCoreRepository<ILiveChatDbContext, LiveChatInboxConfig, Guid>,
    ILiveChatInboxConfigRepository
{
    public EfCoreLiveChatInboxConfigRepository(IDbContextProvider<ILiveChatDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<LiveChatInboxConfig?> FindByEmbedTokenAsync(
        string embedToken,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .FirstOrDefaultAsync(x => x.EmbedToken == embedToken, GetCancellationToken(cancellationToken));
        }
    }

    public virtual async Task<LiveChatInboxConfig?> FindBySlugAsync(
        Guid projectId,
        string slug,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(x => x.ProjectId == projectId && x.Slug == slug, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<LiveChatInboxConfig>> GetListByProjectAsync(
        Guid projectId,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync())
            .Where(x => x.ProjectId == projectId);

        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<bool> SlugExistsAsync(
        Guid projectId,
        string slug,
        Guid? excludingId = null,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync())
            .Where(x => x.ProjectId == projectId && x.Slug == slug);

        if (excludingId.HasValue)
        {
            query = query.Where(x => x.Id != excludingId.Value);
        }

        return await query.AnyAsync(GetCancellationToken(cancellationToken));
    }
}
