using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EventHandlers;

public class KBArticleRAGIndexingEventHandler :
    IDistributedEventHandler<KBArticlePublishedEto>,
    IDistributedEventHandler<KBArticleUpdatedEto>,
    IDistributedEventHandler<KBArticleUnpublishedEto>,
    IDistributedEventHandler<KBArticleDeletedEto>,
    ITransientDependency
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IKBProjectAIWorkspaceResolver _workspaceResolver;
    private readonly KBArticleRagIndexer _articleIndexer;
    private readonly ISufiAIWorkspaceCatalog _workspaceCatalog;
    private readonly IClock _clock;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDistributedEventIdempotencyStore _idempotencyStore;
    private readonly ILogger<KBArticleRAGIndexingEventHandler> _logger;

    public KBArticleRAGIndexingEventHandler(
        IKBArticleRepository articleRepository,
        IKBProjectAIWorkspaceResolver workspaceResolver,
        KBArticleRagIndexer articleIndexer,
        ISufiAIWorkspaceCatalog workspaceCatalog,
        IClock clock,
        ICurrentTenant currentTenant,
        IDistributedEventIdempotencyStore idempotencyStore,
        ILogger<KBArticleRAGIndexingEventHandler> logger)
    {
        _articleRepository = articleRepository;
        _workspaceResolver = workspaceResolver;
        _articleIndexer = articleIndexer;
        _workspaceCatalog = workspaceCatalog;
        _clock = clock;
        _currentTenant = currentTenant;
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    public virtual Task HandleEventAsync(KBArticlePublishedEto eventData)
    {
        return ReindexArticleAsync(eventData);
    }

    public virtual Task HandleEventAsync(KBArticleUpdatedEto eventData)
    {
        return ReindexArticleAsync(eventData);
    }

    public virtual Task HandleEventAsync(KBArticleUnpublishedEto eventData)
    {
        return ReindexArticleAsync(eventData);
    }

    public virtual Task HandleEventAsync(KBArticleDeletedEto eventData)
    {
        return ReindexArticleAsync(eventData);
    }

    /// <summary>
    /// Indexes only the affected article. The document source decides whether the article is
    /// still indexable; when it is not, its stale vectors are removed. The article is marked
    /// Indexed only after the vector store proves chunks for it are retrievable.
    /// </summary>
    protected virtual async Task ReindexArticleAsync(KBArticleEto eventData)
    {
        if (eventData.Id != Guid.Empty &&
            !await _idempotencyStore.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            _logger.LogDebug(
                "Skipping duplicate KB RAG indexing event. EventId={EventId}, ArticleId={ArticleId}",
                eventData.Id,
                eventData.ArticleId);
            return;
        }

        using var tenantScope = _currentTenant.Change(eventData.TenantId);

        var workspace = await _workspaceResolver.ResolveRagWorkspaceAsync(eventData.ProjectId);
        if (workspace == null || workspace.WorkspaceId == Guid.Empty)
        {
            _logger.LogWarning(
                "KnowledgeBase article {ArticleId} has no AI workspace mapping for project {ProjectId}; skipping RAG indexing.",
                eventData.ArticleId,
                eventData.ProjectId);
            return;
        }

        var runtimeWorkspace = await _workspaceCatalog.FindByIdAsync(workspace.WorkspaceId);
        if (runtimeWorkspace == null || !runtimeWorkspace.IsReady || string.IsNullOrWhiteSpace(runtimeWorkspace.Name))
        {
            _logger.LogWarning(
                "KnowledgeBase article {ArticleId} workspace {WorkspaceId} is not ready for project {ProjectId}; skipping RAG indexing.",
                eventData.ArticleId,
                workspace.WorkspaceId,
                eventData.ProjectId);
            return;
        }

        KBArticleRagIndexResult indexResult;
        try
        {
            indexResult = await _articleIndexer.IndexArticleAsync(runtimeWorkspace.Name, eventData.ArticleId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "KnowledgeBase RAG indexing failed for article {ArticleId}, project {ProjectId}, workspace {WorkspaceId}, hooshvare {HooshvareId}.",
                eventData.ArticleId,
                eventData.ProjectId,
                workspace.WorkspaceId,
                workspace.HooshvareId);
            throw;
        }

        _logger.LogDebug(
            "KnowledgeBase RAG indexing completed for article {ArticleId}. Workspace={WorkspaceName}, StoredChunks={StoredChunks}, RetrievableChunks={RetrievableChunks}, Removed={Removed}",
            eventData.ArticleId,
            runtimeWorkspace.Name,
            indexResult.StoredChunkCount,
            indexResult.RetrievableChunkCount,
            indexResult.Removed);

        var article = await _articleRepository.FindAsync(eventData.ArticleId, includeDetails: false);
        if (article == null)
        {
            return;
        }

        if (indexResult.IsIndexed && article.Status == ArticleStatus.Published)
        {
            article.MarkAsIndexed(_clock.Now);
        }
        else
        {
            article.MarkAsNotIndexed();
        }

        await _articleRepository.UpdateAsync(article);
    }
}
