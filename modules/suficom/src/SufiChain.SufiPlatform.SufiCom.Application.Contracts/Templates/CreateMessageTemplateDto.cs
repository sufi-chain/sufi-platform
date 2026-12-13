using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// DTO for creating a new template
/// </summary>
public class CreateMessageTemplateDto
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
    
    [StringLength(500)]
    public string? Description { get; set; }
    
    public List<TemplateVariableDto> Variables { get; set; } = new();
}
