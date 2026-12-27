using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

public class CreateKBProjectDto
{
    [Required]
    [StringLength(KnowledgeBaseConsts.MaxProjectNameLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(HelpDeskConsts.MaxProjectSlugLength)]
    public string? Slug { get; set; }

    [StringLength(KnowledgeBaseConsts.MaxProjectDescriptionLength)]
    public string? Description { get; set; }

    [Required]
    [StringLength(HelpDeskConsts.MaxLanguageCodeLength)]
    public string DefaultLanguage { get; set; } = string.Empty;

    [Required]
    [StringLength(HelpDeskConsts.MaxLanguageDisplayNameLength)]
    public string DefaultLanguageDisplayName { get; set; } = string.Empty;

    public LanguageDirection DefaultLanguageDirection { get; set; } = LanguageDirection.LTR;

    public StorageType StorageType { get; set; } = StorageType.None;
}
