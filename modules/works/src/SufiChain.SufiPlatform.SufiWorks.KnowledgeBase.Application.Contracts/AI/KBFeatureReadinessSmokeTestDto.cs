namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;

public class KBFeatureReadinessSmokeTestDto
{
    public Guid ProjectId { get; set; }
    public Guid ArticleId { get; set; }
    public Guid? HooshvareId { get; set; }
    public string HooshvareName { get; set; } = string.Empty;
    public string WorkspaceName { get; set; } = string.Empty;
    public bool IsReady { get; set; }

    /// <summary>True only when the vector store returned at least one chunk for this article after indexing.</summary>
    public bool ArticleIndexed { get; set; }

    public bool CitationReturned { get; set; }
    public string? FailureReason { get; set; }

    /// <summary>
    /// Stable configuration reason, such as <c>AI:EmbeddingsModelNotConfigured</c> or <c>AI:EmbeddingsCredentialsMissing</c>.
    /// </summary>
    public string? ReasonCode { get; set; }

    /// <summary>Non-blocking diagnostic, for example the citation scored below the default similarity threshold.</summary>
    public string? Warning { get; set; }

    public string? ResolutionSource { get; set; }

    /// <summary>Chunks written by the indexing call.</summary>
    public int StoredChunkCount { get; set; }

    /// <summary>Chunks the vector store returns for the article filter after indexing.</summary>
    public int RetrievableChunkCount { get; set; }

    /// <summary>Total hits returned by the diagnostic search.</summary>
    public int HitCount { get; set; }

    /// <summary>Highest similarity score among the hits, or <c>null</c> when there were none.</summary>
    public float? TopScore { get; set; }

    /// <summary>Similarity score of the best hit that cites this article, or <c>null</c> when none did.</summary>
    public float? ArticleScore { get; set; }

    /// <summary>Similarity threshold used by the diagnostic search.</summary>
    public float MinSimilarityUsed { get; set; }

    /// <summary>Whether the citing chunk would also pass the default runtime threshold.</summary>
    public bool MeetsDefaultSimilarity { get; set; }

    /// <summary>The query text the diagnostic search actually used.</summary>
    public string Query { get; set; } = string.Empty;
}
