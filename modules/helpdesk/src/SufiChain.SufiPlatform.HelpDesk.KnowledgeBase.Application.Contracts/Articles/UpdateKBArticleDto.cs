using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class UpdateKBArticleDto
{
    [Required]
    [StringLength(KnowledgeBaseConsts.MaxLanguageCodeLength)]
    public string LanguageCode { get; set; } = string.Empty;

    [Required]
    [StringLength(KnowledgeBaseConsts.MaxArticleTitleLength)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [StringLength(KnowledgeBaseConsts.MaxArticleSlugLength)]
    public string? Slug { get; set; }

    public Guid? CategoryId { get; set; }

    public ArticleVisibility Visibility { get; set; } = ArticleVisibility.Public;

    [StringLength(KnowledgeBaseConsts.MaxCommitMessageLength)]
    public string? CommitMessage { get; set; }
}
