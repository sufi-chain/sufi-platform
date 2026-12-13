using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;

public class MongoKBArticleVersionRepository :
    MongoDbRepository<IKnowledgeBaseMongoDbContext, KBArticleVersion, Guid>,
    IKBArticleVersionRepository
{
    public MongoKBArticleVersionRepository(IMongoDbContextProvider<IKnowledgeBaseMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<KBArticleVersion>> GetByArticleAsync(
        Guid articleId,
        string? languageCode = null,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(GetCancellationToken(cancellationToken))).Where(x => x.ArticleId == articleId);
        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            query = query.Where(x => x.LanguageCode == languageCode);
        }

        return await query.OrderByDescending(x => x.VersionNumber).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<KBArticleVersion?> FindByVersionNumberAsync(
        Guid articleId,
        int versionNumber,
        string? languageCode = null,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.ArticleId == articleId && x.VersionNumber == versionNumber);
        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            query = query.Where(x => x.LanguageCode == languageCode);
        }

        return await query.FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }
}
