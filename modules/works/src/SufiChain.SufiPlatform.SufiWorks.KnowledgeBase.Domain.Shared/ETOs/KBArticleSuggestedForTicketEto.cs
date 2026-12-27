using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;

[Serializable]
[EventName("SufiWorks.KnowledgeBase.ArticleSuggestedForTicket")]
public class KBArticleSuggestedForTicketEto : SufiIntegrationEto
{
    public Guid TicketId { get; set; }
    public Guid ArticleId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Snippet { get; set; }
}
