using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

/// <summary>
/// Queues the visitor-assistant refresh after the public switch changes.
/// The save returns after the job row is written. Indexing runs later.
/// </summary>
public class HelpDeskKnowledgeBaseVisibilityRagHandler :
    ILocalEventHandler<HelpDeskKnowledgeBaseVisibilityChangedEto>,
    ITransientDependency
{
    private readonly IBackgroundJobManager _backgroundJobManager;
    private readonly ILogger<HelpDeskKnowledgeBaseVisibilityRagHandler> _logger;

    public HelpDeskKnowledgeBaseVisibilityRagHandler(
        IBackgroundJobManager backgroundJobManager,
        ILogger<HelpDeskKnowledgeBaseVisibilityRagHandler> logger)
    {
        _backgroundJobManager = backgroundJobManager;
        _logger = logger;
    }

    public virtual async Task HandleEventAsync(HelpDeskKnowledgeBaseVisibilityChangedEto eventData)
    {
        try
        {
            await _backgroundJobManager.EnqueueAsync(new HelpDeskKnowledgeBaseVisibilityRefreshJobArgs
            {
                ProjectId = eventData.ProjectId,
                TenantId = eventData.TenantId
            });
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Knowledge base public-switch refresh could not be queued for project {ProjectId}.",
                eventData.ProjectId);
        }
    }
}

/// <summary>
/// Rewrites visitor-assistant chunk metadata for one project.
/// A failed index throws so the background job can retry it. The project save has already returned.
/// </summary>
public class HelpDeskKnowledgeBaseVisibilityRefresher : ITransientDependency
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IKBProjectAIWorkspaceResolver _workspaceResolver;
    private readonly ISufiAIRagService _ragService;
    private readonly KBArticleRagIndexer _articleIndexer;
    private readonly ILogger<HelpDeskKnowledgeBaseVisibilityRefresher> _logger;

    public HelpDeskKnowledgeBaseVisibilityRefresher(
        IKBArticleRepository articleRepository,
        IKBProjectAIWorkspaceResolver workspaceResolver,
        ISufiAIRagService ragService,
        KBArticleRagIndexer articleIndexer,
        ILogger<HelpDeskKnowledgeBaseVisibilityRefresher> logger)
    {
        _articleRepository = articleRepository;
        _workspaceResolver = workspaceResolver;
        _ragService = ragService;
        _articleIndexer = articleIndexer;
        _logger = logger;
    }

    public virtual async Task RefreshAsync(Guid projectId)
    {
        if (!await _ragService.IsAvailableAsync())
        {
            return;
        }

        var workspace = await _workspaceResolver.ResolveRagWorkspaceAsync(projectId);
        if (workspace == null || string.IsNullOrWhiteSpace(workspace.WorkspaceName))
        {
            return;
        }

        var articles = await _articleRepository.GetPublishedListAsync(projectId, includeDetails: false);
        Exception? failure = null;
        foreach (var article in articles)
        {
            try
            {
                await _articleIndexer.IndexArticleAsync(workspace.WorkspaceName, article.Id);
            }
            catch (Exception exception)
            {
                failure ??= exception;
                _logger.LogWarning(
                    exception,
                    "Knowledge base public-switch reindex failed for article {ArticleId} in project {ProjectId}.",
                    article.Id,
                    projectId);
            }
        }

        if (failure != null)
        {
            throw failure;
        }
    }
}
