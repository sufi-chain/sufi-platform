using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;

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
