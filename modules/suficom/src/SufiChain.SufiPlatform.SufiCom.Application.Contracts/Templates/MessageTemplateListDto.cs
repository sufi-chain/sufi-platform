using System;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Lightweight DTO for template list/grid display
/// </summary>
public class MessageTemplateListDto : EntityDto<Guid>
{
    public string TemplateKey { get; set; } = string.Empty;
    public string Culture { get; set; } = string.Empty;
    public MessageChannel Channel { get; set; }
    public string ContentPreview { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
    public string? Description { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime? LastModificationTime { get; set; }
}

