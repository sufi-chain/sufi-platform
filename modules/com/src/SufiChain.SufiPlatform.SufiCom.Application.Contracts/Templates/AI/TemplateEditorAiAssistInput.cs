using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Templates.AI;

public class TemplateEditorAiAssistInput
{
    [Required]
    [StringLength(256)]
    public string TemplateKey { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string Culture { get; set; } = string.Empty;

    [Required]
    public MessageChannel Channel { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public string? Subject { get; set; }

    [Required]
    public string Prompt { get; set; } = string.Empty;

    public TemplateEditorAiAction Action { get; set; } = TemplateEditorAiAction.Rewrite;

    public string? Description { get; set; }

    public List<TemplateVariableDto> Variables { get; set; } = new();
}
