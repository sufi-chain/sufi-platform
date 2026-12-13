using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Templates.AI;

public class TemplateEditorAiSessionListInput
{
    [Required]
    [StringLength(256)]
    public string TemplateKey { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string Culture { get; set; } = string.Empty;

    [Required]
    public MessageChannel Channel { get; set; }

    public int MaxResultCount { get; set; } = 20;
}
