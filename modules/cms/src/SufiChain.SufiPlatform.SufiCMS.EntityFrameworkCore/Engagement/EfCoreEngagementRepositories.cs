using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement;

public class EfCoreCommentThreadRepository : EfCoreRepository<ICMSDbContext, CommentThread, Guid>, ICommentThreadRepository
{
    public EfCoreCommentThreadRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<CommentThread?> FindByTargetAsync(string targetType, Guid targetId, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync()).FirstOrDefaultAsync(x => x.TargetType == targetType && x.TargetId == targetId && x.TenantId == tenantId, cancellationToken);
    }
}

public class EfCoreCommentRepository : EfCoreRepository<ICMSDbContext, Comment, Guid>, ICommentRepository
{
    public EfCoreCommentRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<Comment>> GetListByThreadAsync(Guid commentThreadId, CommentStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(x => x.CommentThreadId == commentThreadId);
        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        return await query.OrderByDescending(x => x.CreationTime).ToListAsync(cancellationToken);
    }

    public virtual async Task<List<Comment>> GetPendingListAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.TenantId == tenantId && x.Status == CommentStatus.Pending)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<(List<Comment> Items, long Total)> GetModerationPageAsync(
        Guid? tenantId,
        CommentStatus? status,
        Guid? commentThreadId,
        int skip,
        int max,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(x => x.TenantId == tenantId);
        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (commentThreadId.HasValue)
        {
            query = query.Where(x => x.CommentThreadId == commentThreadId.Value);
        }

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(skip)
            .Take(max)
            .ToListAsync(cancellationToken);
        return (items, total);
    }
}

public class EfCoreReactionRepository : EfCoreRepository<ICMSDbContext, Reaction, Guid>, IReactionRepository
{
    public EfCoreReactionRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<Reaction?> FindByKindAsync(Guid pageId, string kind, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync()).FirstOrDefaultAsync(x => x.PageId == pageId && x.Kind == kind && x.TenantId == tenantId, cancellationToken);
    }

    public virtual async Task<List<Reaction>> GetListByPageAsync(Guid pageId, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.PageId == pageId && x.TenantId == tenantId)
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);
    }
}

public class EfCoreRatingRepository : EfCoreRepository<ICMSDbContext, Rating, Guid>, IRatingRepository
{
    public EfCoreRatingRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<Rating?> FindByUserAsync(Guid pageId, Guid? userId, string? sessionKey, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync()).FirstOrDefaultAsync(x =>
            x.PageId == pageId &&
            x.UserId == userId &&
            x.SessionKey == sessionKey &&
            x.TenantId == tenantId,
            cancellationToken);
    }

    public virtual async Task<List<Rating>> GetListByPageAsync(Guid pageId, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.PageId == pageId && x.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }
}
