using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;

public class EfCoreKBArticleVersionRepository :
    EfCoreRepository<IKnowledgeBaseDbContext, KBArticleVersion, Guid>,
    IKBArticleVersionRepository
{
    public EfCoreKBArticleVersionRepository(IDbContextProvider<IKnowledgeBaseDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<KBArticleVersion>> GetByArticleAsync(
        Guid articleId,
        string? languageCode = null,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetDbSetAsync()).Where(x => x.ArticleId == articleId);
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
        var query = (await GetDbSetAsync()).Where(x => x.ArticleId == articleId && x.VersionNumber == versionNumber);
        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            query = query.Where(x => x.LanguageCode == languageCode);
        }

        return await query.FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }
}
