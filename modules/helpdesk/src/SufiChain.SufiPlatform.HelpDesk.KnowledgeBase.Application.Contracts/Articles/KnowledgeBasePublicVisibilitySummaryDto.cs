namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class KnowledgeBasePublicVisibilitySummaryDto
{
    public int PublicPublishedCount { get; set; }

    public int TotalArticleCount { get; set; }

    public List<KnowledgeBasePublicLanguageCountDto> Languages { get; set; } = [];
}

public class KnowledgeBasePublicLanguageCountDto
{
    public string LanguageCode { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public int PublicPublishedCount { get; set; }
}
