namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class KBArticleIndexingStatusDto
{
    public Guid ArticleId { get; set; }
    public bool IsIndexed { get; set; }
    public DateTime? LastIndexedTime { get; set; }
    public string? IndexingError { get; set; }
    public bool IsRagAvailable { get; set; }
    public bool HasRagWorkspace { get; set; }
    public string? RagConfigurationMessage { get; set; }
}
