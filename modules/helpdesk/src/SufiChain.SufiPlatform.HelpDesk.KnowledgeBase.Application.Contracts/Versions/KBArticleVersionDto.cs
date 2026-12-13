using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class KBArticleVersionDto : EntityDto<Guid>
{
    public Guid ArticleId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public int VersionNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string CommitMessage { get; set; } = string.Empty;
    public string? GitCommitHash { get; set; }
    public Guid? CreatedBy { get; set; }
    public string? AuthorName { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime? PublishedTime { get; set; }
    public bool IsDraft { get; set; }
}
