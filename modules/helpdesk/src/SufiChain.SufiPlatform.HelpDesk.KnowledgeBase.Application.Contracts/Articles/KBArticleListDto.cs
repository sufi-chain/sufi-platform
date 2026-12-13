using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class KBArticleListDto : FullAuditedEntityDto<Guid>
{
    public Guid ProjectId { get; set; }
    public Guid CategoryId { get; set; }
    public Guid? TranslationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public ArticleStatus Status { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public ArticleVisibility Visibility { get; set; }
    public long ViewCount { get; set; }
    public bool IsIndexed { get; set; }
    public DateTime? LastIndexedTime { get; set; }
    public string? IndexingError { get; set; }
    public List<string> AvailableLanguageCodes { get; set; } = [];
}
