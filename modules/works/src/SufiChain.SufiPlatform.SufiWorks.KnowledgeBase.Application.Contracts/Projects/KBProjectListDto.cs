using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

public class KBProjectListDto : FullAuditedEntityDto<Guid>
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DefaultLanguage { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsKnowledgeBasePublic { get; set; } = HelpDeskConsts.DefaultIsKnowledgeBasePublic;
    public StorageType StorageType { get; set; }
    public List<HelpDeskProjectLanguageDto> Languages { get; set; } = [];
}
