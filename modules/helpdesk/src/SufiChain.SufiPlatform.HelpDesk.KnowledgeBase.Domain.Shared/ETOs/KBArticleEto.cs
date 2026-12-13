using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.ETOs;

[Serializable]
public abstract class KBArticleEto : SufiIntegrationEto
{
    public Guid ArticleId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public ArticleStatus Status { get; set; }
}
