using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class CreateHelpDeskProjectDto
{
    [Required]
    [StringLength(HelpDeskConsts.MaxProjectNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(HelpDeskConsts.MaxProjectKeyLength, MinimumLength = HelpDeskConsts.MinProjectKeyLength)]
    public string Key { get; set; } = string.Empty;

    [StringLength(HelpDeskConsts.MaxProjectSlugLength)]
    public string? Slug { get; set; }
    public string? Description { get; set; }
    public StorageType StorageType { get; set; } = StorageType.None;
}
