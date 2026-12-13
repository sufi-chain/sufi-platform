using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.HelpDesk;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;

public class UpdateKBProjectDto
{
    [Required]
    [StringLength(KnowledgeBaseConsts.MaxProjectNameLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(HelpDeskConsts.MaxProjectSlugLength)]
    public string? Slug { get; set; }

    [StringLength(KnowledgeBaseConsts.MaxProjectDescriptionLength)]
    public string? Description { get; set; }

    [Required]
    [StringLength(KnowledgeBaseConsts.MaxLanguageCodeLength)]
    public string DefaultLanguage { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public StorageType StorageType { get; set; } = StorageType.None;
}
