using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class HelpDeskProjectLanguageDto
{
    [Required]
    [StringLength(HelpDeskConsts.MaxLanguageCodeLength)]
    public string LanguageCode { get; set; } = string.Empty;

    [Required]
    [StringLength(HelpDeskConsts.MaxLanguageDisplayNameLength)]
    public string DisplayName { get; set; } = string.Empty;

    public LanguageDirection Direction { get; set; } = LanguageDirection.LTR;
}
