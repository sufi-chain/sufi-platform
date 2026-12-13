using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement;

public interface ICommentThreadRepository : IRepository<CommentThread, Guid>
{
    Task<CommentThread?> FindByTargetAsync(string targetType, Guid targetId, Guid? tenantId = null, CancellationToken cancellationToken = default);
}

public interface ICommentRepository : IRepository<Comment, Guid>
{
    Task<List<Comment>> GetListByThreadAsync(Guid commentThreadId, CommentStatus? status = null, CancellationToken cancellationToken = default);
    Task<List<Comment>> GetPendingListAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
    Task<(List<Comment> Items, long Total)> GetModerationPageAsync(
        Guid? tenantId,
        CommentStatus? status,
        Guid? commentThreadId,
        int skip,
        int max,
        CancellationToken cancellationToken = default);
}

public interface IReactionRepository : IRepository<Reaction, Guid>
{
    Task<Reaction?> FindByKindAsync(Guid pageId, string kind, Guid? tenantId = null, CancellationToken cancellationToken = default);
    Task<List<Reaction>> GetListByPageAsync(Guid pageId, Guid? tenantId = null, CancellationToken cancellationToken = default);
}

public interface IRatingRepository : IRepository<Rating, Guid>
{
    Task<Rating?> FindByUserAsync(Guid pageId, Guid? userId, string? sessionKey, Guid? tenantId = null, CancellationToken cancellationToken = default);
    Task<List<Rating>> GetListByPageAsync(Guid pageId, Guid? tenantId = null, CancellationToken cancellationToken = default);
}
