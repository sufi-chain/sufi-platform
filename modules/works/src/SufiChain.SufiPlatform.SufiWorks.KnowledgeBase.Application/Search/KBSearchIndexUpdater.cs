using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public class KBSearchIndexUpdater : IKBSearchIndexUpdater, ITransientDependency
{
    private readonly IDistributedCache _distributedCache;
    private readonly ILogger<KBSearchIndexUpdater> _logger;

    public KBSearchIndexUpdater(
        IDistributedCache distributedCache,
        ILogger<KBSearchIndexUpdater> logger)
    {
        _distributedCache = distributedCache;
        _logger = logger;
    }

    public virtual async Task UpsertAsync(KBSearchIndexArticleDto article, CancellationToken cancellationToken = default)
    {
        await InvalidateArticleCachesAsync(article, cancellationToken);
        _logger.LogInformation("KnowledgeBase human search index upsert requested for article {ArticleId}.", article.ArticleId);
    }

    public virtual async Task RemoveAsync(KBSearchIndexArticleDto article, CancellationToken cancellationToken = default)
    {
        await InvalidateArticleCachesAsync(article, cancellationToken);
        _logger.LogInformation("KnowledgeBase human search index remove requested for article {ArticleId}.", article.ArticleId);
    }

    public virtual Task ReindexAsync(KBSearchInput input, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("KnowledgeBase human search reindex requested for ProjectId={ProjectId}, Language={LanguageCode}.", input.ProjectId, input.LanguageCode);
        return Task.CompletedTask;
    }

    protected virtual async Task InvalidateArticleCachesAsync(KBSearchIndexArticleDto article, CancellationToken cancellationToken)
    {
        foreach (var key in KBSearchCacheKeys.ArticleInvalidationKeys(article.TenantId, article.ProjectId, article.LanguageCode, article.Slug))
        {
            await _distributedCache.RemoveAsync(key, cancellationToken);
        }
    }
}
