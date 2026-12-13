using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;

public class GetKBProjectsInput : PagedAndSortedResultRequestDto
{
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
    public StorageType? StorageType { get; set; }
}
