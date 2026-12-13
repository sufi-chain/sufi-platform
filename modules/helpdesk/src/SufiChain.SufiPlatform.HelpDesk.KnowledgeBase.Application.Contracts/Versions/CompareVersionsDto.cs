namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class CompareVersionsDto
{
    public KBArticleVersionDto Source { get; set; } = default!;
    public KBArticleVersionDto Target { get; set; } = default!;
    public string SourceContent { get; set; } = string.Empty;
    public string TargetContent { get; set; } = string.Empty;
}
