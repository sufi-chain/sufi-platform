using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

public class KBProjectDto : FullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? Key { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DefaultLanguage { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsKnowledgeBasePublic { get; set; } = HelpDeskConsts.DefaultIsKnowledgeBasePublic;
    public StorageType StorageType { get; set; }
    public List<HelpDeskProjectLanguageDto> Languages { get; set; } = [];
    public List<HelpDeskProjectAiWorkspaceAssignmentDto> AiWorkspaceAssignments { get; set; } = [];
}

/// <summary>
/// Anonymous project payload. It carries the public catalog fields and omits tenant, storage, workspace bindings, and audit identity.
/// </summary>
public class KBPublicProjectDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DefaultLanguage { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsKnowledgeBasePublic { get; set; }
    public List<HelpDeskProjectLanguageDto> Languages { get; set; } = [];
}
