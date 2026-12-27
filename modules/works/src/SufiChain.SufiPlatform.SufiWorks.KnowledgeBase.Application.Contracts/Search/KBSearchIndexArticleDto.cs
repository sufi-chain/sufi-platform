using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public class KBSearchIndexArticleDto
{
    public Guid ArticleId { get; set; }

    public Guid ProjectId { get; set; }

    public Guid CategoryId { get; set; }

    public Guid? TenantId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string LanguageCode { get; set; } = string.Empty;

    public ArticleStatus Status { get; set; }
}
