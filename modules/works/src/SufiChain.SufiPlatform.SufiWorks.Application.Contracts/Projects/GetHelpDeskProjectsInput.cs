using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class GetHelpDeskProjectsInput : PagedAndSortedResultRequestDto
{
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsKnowledgeBasePublic { get; set; }
}
