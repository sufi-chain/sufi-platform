using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class GetKBArticlesInput : PagedAndSortedResultRequestDto
{
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? Keyword { get; set; }
    public ArticleStatus? Status { get; set; }
    public string? LanguageCode { get; set; }
    public ArticleVisibility? Visibility { get; set; }
}
