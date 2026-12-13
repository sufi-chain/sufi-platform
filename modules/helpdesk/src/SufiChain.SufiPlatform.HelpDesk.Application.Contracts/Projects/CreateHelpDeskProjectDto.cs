using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
namespace SufiChain.SufiPlatform.HelpDesk.Projects;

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
