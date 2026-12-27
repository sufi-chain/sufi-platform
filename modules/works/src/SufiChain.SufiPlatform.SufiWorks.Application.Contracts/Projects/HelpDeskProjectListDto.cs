using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiWorks;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class HelpDeskProjectListDto : FullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Key { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DefaultLanguage { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsKnowledgeBasePublic { get; set; } = HelpDeskConsts.DefaultIsKnowledgeBasePublic;
    public StorageType StorageType { get; set; }
    public List<HelpDeskProjectLanguageDto> Languages { get; set; } = [];
}
