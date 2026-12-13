using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class GetKBArticleIndexingStatusInput
{
    [Required]
    public List<Guid> ArticleIds { get; set; } = [];
}
