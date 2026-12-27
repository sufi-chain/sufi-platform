using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class GetKBArticleIndexingStatusInput
{
    [Required]
    public List<Guid> ArticleIds { get; set; } = [];
}
