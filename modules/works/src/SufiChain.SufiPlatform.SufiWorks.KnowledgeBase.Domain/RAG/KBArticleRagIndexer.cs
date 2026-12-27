using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;

/// <summary>
/// Indexes one knowledge-base article into the project's RAG-indexing workspace and proves
/// that chunks for that exact article are retrievable before reporting it as indexed.
/// </summary>
public class KBArticleRagIndexer : ITransientDependency
{
    public const string ArticleIdMetadataKey = "articleId";

    private readonly ISufiAIRagService _ragService;

    public KBArticleRagIndexer(ISufiAIRagService ragService)
    {
        _ragService = ragService;
    }

    public virtual async Task<KBArticleRagIndexResult> IndexArticleAsync(
        string workspaceName,
        Guid articleId,
        CancellationToken cancellationToken = default)
    {
        var documentId = articleId.ToString("D");
        SufiAIRagIndexDocumentResult indexResult;
        try
        {
            indexResult = await _ragService.IndexDocumentAsync(new SufiAIRagIndexDocumentRequest
            {
                WorkspaceName = workspaceName,
                SourceName = KBArticleDocumentSource.Name,
                DocumentId = documentId
            }, cancellationToken);
        }
        catch (BusinessException exception) when (
            exception.Code == "AI:EmbeddingGenerationFailed" && !cancellationToken.IsCancellationRequested)
        {
            // Preserve provider diagnostics in the exception chain, not in user-facing data.
            throw new BusinessException(KnowledgeBaseErrorCodes.RagEmbeddingFailed, innerException: exception)
                .WithData("WorkspaceName", workspaceName);
        }

        var retrievableChunkCount = indexResult.StoredChunkCount > 0
            ? await CountArticleChunksAsync(workspaceName, articleId, cancellationToken)
            : 0;

        return new KBArticleRagIndexResult
        {
            ArticleId = articleId,
            WorkspaceName = workspaceName,
            StoredChunkCount = indexResult.StoredChunkCount,
            RetrievableChunkCount = retrievableChunkCount,
            Removed = indexResult.Removed
        };
    }

    public virtual Task<int> CountArticleChunksAsync(
        string workspaceName,
        Guid articleId,
        CancellationToken cancellationToken = default)
    {
        return _ragService.CountAsync(new SufiAIRagCountRequest
        {
            WorkspaceName = workspaceName,
            SourceName = KBArticleDocumentSource.Name,
            MetadataFilters = BuildArticleFilter(articleId)
        }, cancellationToken);
    }

    public static Dictionary<string, string> BuildArticleFilter(Guid articleId)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [ArticleIdMetadataKey] = articleId.ToString("D")
        };
    }
}

public class KBArticleRagIndexResult
{
    public Guid ArticleId { get; init; }

    public string WorkspaceName { get; init; } = string.Empty;

    /// <summary>Chunks written by the indexing call.</summary>
    public int StoredChunkCount { get; init; }

    /// <summary>Chunks the vector store returns for the <c>articleId</c> filter after the write.</summary>
    public int RetrievableChunkCount { get; init; }

    public bool Removed { get; init; }

    /// <summary>True only when at least one chunk for this article is retrievable through the search filter path.</summary>
    public bool IsIndexed => RetrievableChunkCount > 0;
}
