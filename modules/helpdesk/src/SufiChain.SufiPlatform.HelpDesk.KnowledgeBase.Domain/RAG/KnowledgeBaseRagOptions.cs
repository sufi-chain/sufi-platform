namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.RAG;

public class KnowledgeBaseRagOptions
{
    public string? PublicBaseUrl { get; set; }
    public string PublicArticlePathTemplate { get; set; } = "/kb/{projectId}/{languageCode}/{slug}";
    /// <summary>
    /// When true, only public articles are indexed. Default false (#341): internal articles are indexed too,
    /// and retrieval filters them by audience (HelpDeskKnowledgeBaseAudienceRagFilter). Private articles are never indexed.
    /// </summary>
    public bool PublicOnlyIndexing { get; set; }
}
