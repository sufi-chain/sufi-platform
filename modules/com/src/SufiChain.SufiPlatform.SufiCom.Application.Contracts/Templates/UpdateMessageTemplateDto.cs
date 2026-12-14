using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// DTO for updating an existing template
/// </summary>
public class UpdateMessageTemplateDto
{
    [Required]
    public string Content { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string? Description { get; set; }
    
    public List<TemplateVariableDto> Variables { get; set; } = new();
}
