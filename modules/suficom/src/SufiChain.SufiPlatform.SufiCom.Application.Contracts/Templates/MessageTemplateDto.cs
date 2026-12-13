using System;
using System.Collections.Generic;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Full DTO for message template with all metadata
/// </summary>
public class MessageTemplateDto : FullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public string TemplateKey { get; set; } = string.Empty;
    public string Culture { get; set; } = string.Empty;
    public MessageChannel Channel { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
    public string? Description { get; set; }
    public List<TemplateVariableDto> Variables { get; set; } = new();
}

