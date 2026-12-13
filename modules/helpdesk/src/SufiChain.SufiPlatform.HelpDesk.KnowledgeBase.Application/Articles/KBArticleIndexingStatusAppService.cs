using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

[RequiresFeature(HelpDeskFeatures.Names.KnowledgeBase)]
public class KBArticleIndexingStatusAppService : SufiApplicationService, IKBArticleIndexingStatusAppService
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IKBProjectAIWorkspaceResolver _workspaceResolver;
    private readonly ISufiAIRagService _ragService;
    private readonly KBArticleRagIndexer _articleIndexer;

    public KBArticleIndexingStatusAppService(
        IKBArticleRepository articleRepository,
        IKBProjectAIWorkspaceResolver workspaceResolver,
        ISufiAIRagService ragService,
        KBArticleRagIndexer articleIndexer)
    {
        _articleRepository = articleRepository;
        _workspaceResolver = workspaceResolver;
        _ragService = ragService;
        _articleIndexer = articleIndexer;
    }

    [Authorize(KnowledgeBasePermissions.Articles.Default)]
    public virtual async Task<KBArticleIndexingStatusDto> GetAsync(Guid articleId)
    {
        var article = await _articleRepository.GetAsync(articleId, includeDetails: false);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        return await MapToStatusDtoAsync(article);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Default)]
    public virtual async Task<List<KBArticleIndexingStatusDto>> GetListAsync(GetKBArticleIndexingStatusInput input)
    {
        var result = new List<KBArticleIndexingStatusDto>();
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);

        foreach (var articleId in input.ArticleIds.Distinct())
        {
            var article = await _articleRepository.FindAsync(articleId, includeDetails: false);
            if (article == null)
            {
                continue;
            }

            if (!scope.Allows(article.ProjectId))
            {
                continue;
            }

            result.Add(await MapToStatusDtoAsync(article));
        }

        return result;
    }

    [Authorize(KnowledgeBasePermissions.Articles.Index)]
    public virtual async Task<KBArticleIndexingStatusDto> RetryAsync(Guid articleId)
    {
        var article = await _articleRepository.GetAsync(articleId, includeDetails: false);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        if (!await _ragService.IsAvailableAsync())
        {
            return await MapToStatusDtoAsync(article, L["KnowledgeBase:RagProviderNotConfigured"].Value, false);
        }

        if (article.Status != ArticleStatus.Published)
        {
            return await MapToStatusDtoAsync(article, L["KnowledgeBase:ArticleMustBePublishedForIndexing"].Value);
        }

        var workspace = await _workspaceResolver.ResolveRagWorkspaceAsync(article.ProjectId);
        if (workspace == null || string.IsNullOrWhiteSpace(workspace.WorkspaceName))
        {
            throw new BusinessException(
                    KnowledgeBaseErrorCodes.RagWorkspaceNotConfigured,
                    L["KnowledgeBase:RagWorkspaceNotConfigured"].Value)
                .WithData("ProjectId", article.ProjectId);
        }

        var indexResult = await _articleIndexer.IndexArticleAsync(workspace.WorkspaceName, article.Id);
        if (indexResult.IsIndexed)
        {
            article.MarkAsIndexed(Clock.Now);
        }
        else
        {
            article.MarkAsNotIndexed();
        }

        await _articleRepository.UpdateAsync(article);

        return indexResult.IsIndexed
            ? await MapToStatusDtoAsync(article)
            : await MapToStatusDtoAsync(article, L["KnowledgeBase:RagArticleChunksNotStored"].Value);
    }

    protected virtual async Task<KBArticleIndexingStatusDto> MapToStatusDtoAsync(
        KBArticle article,
        string? indexingError = null,
        bool? isRagAvailable = null)
    {
        var ragAvailable = isRagAvailable ?? await _ragService.IsAvailableAsync();
        var workspace = await _workspaceResolver.ResolveRagWorkspaceAsync(article.ProjectId);
        var hasRagWorkspace = workspace != null && !string.IsNullOrWhiteSpace(workspace.WorkspaceName);
        indexingError ??= ResolveIndexingError(article, ragAvailable, hasRagWorkspace);

        return new KBArticleIndexingStatusDto
        {
            ArticleId = article.Id,
            IsIndexed = article.IsIndexed,
            LastIndexedTime = article.LastIndexedTime,
            IndexingError = indexingError,
            IsRagAvailable = ragAvailable,
            HasRagWorkspace = hasRagWorkspace,
            RagConfigurationMessage = ragAvailable ? null : L["KnowledgeBase:RagProviderNotConfigured"].Value
        };
    }

    protected virtual string? ResolveIndexingError(
        KBArticle article,
        bool isRagAvailable,
        bool hasRagWorkspace)
    {
        if (!isRagAvailable)
        {
            return L["KnowledgeBase:RagProviderNotConfigured"].Value;
        }

        if (article.Status != ArticleStatus.Published)
        {
            return L["KnowledgeBase:ArticleMustBePublishedForIndexing"].Value;
        }

        return !hasRagWorkspace
            ? L["KnowledgeBase:RagWorkspaceNotConfigured"].Value
            : null;
    }
}
