using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;

public interface IKBArticleRepository : IRepository<KBArticle, Guid>
{
    Task<KBArticle?> FindBySlugAsync(Guid projectId, string languageCode, string slug, bool includeDetails = true, CancellationToken cancellationToken = default);
    Task<KBArticleTranslation?> FindTranslationAsync(Guid articleId, string languageCode, CancellationToken cancellationToken = default);
    Task<List<KBArticle>> GetPublishedListAsync(Guid projectId, string? languageCode = null, Guid? categoryId = null, bool includeDetails = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads every article with its translations. Keyword search reads title, slug, and content from those rows.
    /// </summary>
    Task<List<KBArticle>> GetListWithTranslationsAsync(CancellationToken cancellationToken = default);
    Task<List<KBArticle>> GetIndexableListAsync(Guid projectId, int skipCount = 0, int maxResultCount = 100, CancellationToken cancellationToken = default);
    Task<long> GetCountAsync(Guid projectId, string? keyword = null, ArticleStatus? status = null, string? languageCode = null, Guid? categoryId = null, CancellationToken cancellationToken = default);
}
