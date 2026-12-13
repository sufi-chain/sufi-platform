using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class CreateKBArticleDto
{
    [Required]
    public Guid ProjectId { get; set; }

    [Required]
    public Guid CategoryId { get; set; }

    [Required]
    [StringLength(KnowledgeBaseConsts.MaxLanguageCodeLength)]
    public string LanguageCode { get; set; } = string.Empty;

    [Required]
    [StringLength(KnowledgeBaseConsts.MaxArticleTitleLength)]
    public string Title { get; set; } = string.Empty;

    [StringLength(KnowledgeBaseConsts.MaxArticleSlugLength)]
    public string? Slug { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public ArticleVisibility Visibility { get; set; } = ArticleVisibility.Public;
}
