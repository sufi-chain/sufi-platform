using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCMS.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement;

public class MongoCommentThreadRepository : MongoDbRepository<ICMSMongoDbContext, CommentThread, Guid>, ICommentThreadRepository
{
    public MongoCommentThreadRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<CommentThread?> FindByTargetAsync(string targetType, Guid targetId, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetCollectionAsync(cancellationToken)).Find(x => x.TargetType == targetType && x.TargetId == targetId && x.TenantId == tenantId && !x.IsDeleted).FirstOrDefaultAsync(cancellationToken);
    }
}

public class MongoCommentRepository : MongoDbRepository<ICMSMongoDbContext, Comment, Guid>, ICommentRepository
{
    public MongoCommentRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<Comment>> GetListByThreadAsync(Guid commentThreadId, CommentStatus? status = null, CancellationToken cancellationToken = default)
    {
        var filter = Builders<Comment>.Filter.Eq(x => x.CommentThreadId, commentThreadId)
            & Builders<Comment>.Filter.Eq(x => x.IsDeleted, false);
        if (status.HasValue)
        {
            filter &= Builders<Comment>.Filter.Eq(x => x.Status, status.Value);
        }

        return await (await GetCollectionAsync(cancellationToken)).Find(filter).SortByDescending(x => x.CreationTime).ToListAsync(cancellationToken);
    }

    public virtual async Task<List<Comment>> GetPendingListAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        var filter = Builders<Comment>.Filter.Eq(x => x.TenantId, tenantId)
            & Builders<Comment>.Filter.Eq(x => x.Status, CommentStatus.Pending)
            & Builders<Comment>.Filter.Eq(x => x.IsDeleted, false);
        return await (await GetCollectionAsync(cancellationToken)).Find(filter).SortByDescending(x => x.CreationTime).ToListAsync(cancellationToken);
    }

    public virtual async Task<(List<Comment> Items, long Total)> GetModerationPageAsync(
        Guid? tenantId,
        CommentStatus? status,
        Guid? commentThreadId,
        int skip,
        int max,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<Comment>.Filter.Eq(x => x.TenantId, tenantId)
            & Builders<Comment>.Filter.Eq(x => x.IsDeleted, false);
        if (status.HasValue)
        {
            filter &= Builders<Comment>.Filter.Eq(x => x.Status, status.Value);
        }

        if (commentThreadId.HasValue)
        {
            filter &= Builders<Comment>.Filter.Eq(x => x.CommentThreadId, commentThreadId.Value);
        }

        var collection = await GetCollectionAsync(cancellationToken);
        var total = await collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var items = await collection.Find(filter)
            .SortByDescending(x => x.CreationTime)
            .Skip(skip)
            .Limit(max)
            .ToListAsync(cancellationToken);
        return (items, total);
    }
}

public class MongoReactionRepository : MongoDbRepository<ICMSMongoDbContext, Reaction, Guid>, IReactionRepository
{
    public MongoReactionRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<Reaction?> FindByKindAsync(Guid pageId, string kind, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetCollectionAsync(cancellationToken)).Find(x => x.PageId == pageId && x.Kind == kind && x.TenantId == tenantId && !x.IsDeleted).FirstOrDefaultAsync(cancellationToken);
    }

    public virtual async Task<List<Reaction>> GetListByPageAsync(Guid pageId, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetCollectionAsync(cancellationToken))
            .Find(x => x.PageId == pageId && x.TenantId == tenantId && !x.IsDeleted)
            .SortByDescending(x => x.Count)
            .ToListAsync(cancellationToken);
    }
}

public class MongoRatingRepository : MongoDbRepository<ICMSMongoDbContext, Rating, Guid>, IRatingRepository
{
    public MongoRatingRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<Rating?> FindByUserAsync(Guid pageId, Guid? userId, string? sessionKey, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetCollectionAsync(cancellationToken))
            .Find(x => x.PageId == pageId && x.UserId == userId && x.SessionKey == sessionKey && x.TenantId == tenantId && !x.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public virtual async Task<List<Rating>> GetListByPageAsync(Guid pageId, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetCollectionAsync(cancellationToken))
            .Find(x => x.PageId == pageId && x.TenantId == tenantId && !x.IsDeleted)
            .ToListAsync(cancellationToken);
    }
}
