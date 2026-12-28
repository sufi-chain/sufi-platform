using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;

[Authorize(KnowledgeBasePermissions.Articles.Index)]
public class KBRagSmokeTestAppService : SufiApplicationService, IKBRagSmokeTestAppService
{
    /// <summary>
    /// Hooshvare question-to-passage floor (<see cref="HooshvareRagRuntimeOptionsDefaults.SearchMinSimilarity"/>).
    /// The vector-store provider still defaults to <c>0.7</c> when a caller leaves MinSimilarity unset.
    /// </summary>
    public const float DefaultMinSimilarity = HooshvareRagRuntimeOptionsDefaults.SearchMinSimilarity;

    /// <summary>
    /// Deliberately low so the diagnostic can tell "no vectors for this article" apart from
    /// "vectors exist but the query scores poorly" (which the default threshold would hide).
    /// </summary>
    public const float SmokeTestMinSimilarity = 0.1f;

    private const int DefaultQueryContentLength = 400;

    private readonly IKBArticleRepository _articleRepository;
    private readonly IKBProjectAIWorkspaceResolver _workspaceResolver;
    private readonly ISufiAIRagService _ragService;
    private readonly ISufiAIWorkspaceCatalog _workspaceCatalog;
    private readonly KBArticleRagIndexer _articleIndexer;
    private readonly IHooshvareRagCircuitStore _ragCircuit;

    public KBRagSmokeTestAppService(
        IKBArticleRepository articleRepository,
        IKBProjectAIWorkspaceResolver workspaceResolver,
        ISufiAIRagService ragService,
        ISufiAIWorkspaceCatalog workspaceCatalog,
        KBArticleRagIndexer articleIndexer,
        IHooshvareRagCircuitStore ragCircuit)
    {
        LocalizationResource = typeof(Localization.KnowledgeBaseResource);
        _articleRepository = articleRepository;
        _workspaceResolver = workspaceResolver;
        _ragService = ragService;
        _workspaceCatalog = workspaceCatalog;
        _articleIndexer = articleIndexer;
        _ragCircuit = ragCircuit;
    }

    public virtual async Task<KBFeatureReadinessSmokeTestDto> RunAsync(Guid projectId, Guid articleId, string query)
    {
        var result = new KBFeatureReadinessSmokeTestDto
        {
            ProjectId = projectId,
            ArticleId = articleId,
            MinSimilarityUsed = SmokeTestMinSimilarity
        };

        if (!await _ragService.IsAvailableAsync())
        {
            result.FailureReason = L["KnowledgeBase:RagProviderNotConfigured"].Value;
            return result;
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var article = await _articleRepository.GetAsync(articleId, includeDetails: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        if (article.ProjectId != projectId || article.Status != ArticleStatus.Published)
        {
            result.FailureReason = L["KnowledgeBase:ArticleMustBePublishedForIndexing"].Value;
            return result;
        }

        var workspace = await _workspaceResolver.ResolveRagWorkspaceAsync(projectId);
        if (workspace == null || workspace.WorkspaceId == Guid.Empty)
        {
            throw new BusinessException(
                    KnowledgeBaseErrorCodes.RagWorkspaceNotConfigured,
                    L["KnowledgeBase:RagWorkspaceNotConfigured"].Value)
                .WithData("ProjectId", projectId);
        }

        var runtimeWorkspace = await _workspaceCatalog.FindByIdAsync(workspace.WorkspaceId);
        if (runtimeWorkspace == null || !runtimeWorkspace.IsReady || string.IsNullOrWhiteSpace(runtimeWorkspace.Name))
        {
            throw new BusinessException(
                    KnowledgeBaseErrorCodes.RagWorkspaceNotConfigured,
                    L["KnowledgeBase:RagWorkspaceNotConfigured"].Value)
                .WithData("ProjectId", projectId)
                .WithData("WorkspaceId", workspace.WorkspaceId);
        }

        result.HooshvareId = workspace.HooshvareId;
        result.HooshvareName = workspace.HooshvareName;
        result.WorkspaceName = runtimeWorkspace.Name;
        result.ResolutionSource = "Project";

        KBArticleRagIndexResult indexResult;
        try
        {
            indexResult = await _articleIndexer.IndexArticleAsync(runtimeWorkspace.Name, articleId);
        }
        catch (BusinessException exception) when (TryApplyEmbeddingsConfigurationFailure(result, exception))
        {
            return result;
        }

        result.StoredChunkCount = indexResult.StoredChunkCount;
        result.RetrievableChunkCount = indexResult.RetrievableChunkCount;
        result.ArticleIndexed = indexResult.IsIndexed;

        if (result.ArticleIndexed)
        {
            article.MarkAsIndexed(Clock.Now);
        }
        else
        {
            article.MarkAsNotIndexed();
        }

        await _articleRepository.UpdateAsync(article);

        if (!result.ArticleIndexed)
        {
            result.FailureReason = L["KnowledgeBase:RagArticleChunksNotStored"].Value;
            return result;
        }

        result.Query = ResolveQuery(article, query);
        SufiAIRagSearchResult hits;
        try
        {
            hits = await _ragService.SearchAsync(new SufiAIRagSearchRequest
            {
                WorkspaceName = runtimeWorkspace.Name,
                Query = result.Query,
                MaxResults = 10,
                MinSimilarity = SmokeTestMinSimilarity,
                SourceName = KBArticleDocumentSource.Name,
                MetadataFilters =
                {
                    ["projectId"] = projectId.ToString("D")
                }
            });
        }
        catch (BusinessException exception) when (TryApplyEmbeddingsConfigurationFailure(result, exception))
        {
            return result;
        }

        result.HitCount = hits.Chunks.Count;
        result.TopScore = hits.Chunks.Count == 0 ? null : hits.Chunks.Max(x => x.Score);

        var citing = hits.Chunks
            .Where(chunk => CitesArticle(chunk, articleId))
            .OrderByDescending(chunk => chunk.Score)
            .FirstOrDefault();
        result.CitationReturned = citing != null;
        result.ArticleScore = citing?.Score;
        result.MeetsDefaultSimilarity = citing != null && citing.Score >= DefaultMinSimilarity;

        result.IsReady = result.ArticleIndexed && result.CitationReturned;
        if (!result.IsReady)
        {
            result.FailureReason = L["KnowledgeBase:RagCitationNotReturned"].Value;
        }
        else
        {
            await _ragCircuit.CloseAsync(runtimeWorkspace.Name);
            if (!result.MeetsDefaultSimilarity)
            {
                result.Warning = L["KnowledgeBase:RagCitationBelowDefaultSimilarity"].Value;
            }
        }

        return result;
    }

    /// <summary>
    /// Records <see cref="HooshvareRagReasonCodes.EmbeddingsModelNotConfigured"/> or
    /// <see cref="HooshvareRagReasonCodes.EmbeddingsCredentialsMissing"/> on the smoke result.
    /// Returns false for every other business exception so the caller still throws.
    /// </summary>
    private bool TryApplyEmbeddingsConfigurationFailure(KBFeatureReadinessSmokeTestDto result, Exception exception)
    {
        var code = FindEmbeddingsConfigurationCode(exception);
        if (code == null)
        {
            return false;
        }

        result.IsReady = false;
        result.ReasonCode = code;
        result.FailureReason = code == HooshvareRagReasonCodes.EmbeddingsModelNotConfigured
            ? L["KnowledgeBase:RagEmbeddingsModelNotConfigured"].Value
            : L["KnowledgeBase:RagEmbeddingsCredentialsMissing"].Value;
        return true;
    }

    internal static string? FindEmbeddingsConfigurationCode(Exception exception)
    {
        for (Exception? current = exception; current != null; current = current.InnerException)
        {
            if (current is not BusinessException business || string.IsNullOrWhiteSpace(business.Code))
            {
                continue;
            }

            if (business.Code == HooshvareRagReasonCodes.EmbeddingsModelNotConfigured
                || business.Code == HooshvareRagReasonCodes.EmbeddingsCredentialsMissing)
            {
                return business.Code;
            }
        }

        return null;
    }

    public static bool CitesArticle(SufiAIDocumentChunk chunk, Guid articleId)
    {
        var expected = articleId.ToString("D");
        return string.Equals(chunk.SourceName, KBArticleDocumentSource.Name, StringComparison.OrdinalIgnoreCase) &&
               (string.Equals(chunk.SourceId, expected, StringComparison.OrdinalIgnoreCase) ||
                chunk.Metadata.TryGetValue(KBArticleRagIndexer.ArticleIdMetadataKey, out var metadataArticleId) &&
                string.Equals(metadataArticleId?.ToString(), expected, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// A title-only query often scores below the runtime threshold even when the article is indexed.
    /// When the caller supplies no query, combine the title with the opening content so the
    /// diagnostic embeds text that actually resembles the stored chunk.
    /// </summary>
    protected virtual string ResolveQuery(KBArticle article, string? query)
    {
        if (!string.IsNullOrWhiteSpace(query))
        {
            return query.Trim();
        }

        var translation = article.FindPreferredTranslation();
        if (translation == null)
        {
            return article.Id.ToString("D");
        }

        var content = (translation.Content ?? string.Empty).Trim();
        if (content.Length > DefaultQueryContentLength)
        {
            content = content[..DefaultQueryContentLength];
        }

        return string.IsNullOrWhiteSpace(content)
            ? translation.Title
            : $"{translation.Title}\n\n{content}";
    }
}
