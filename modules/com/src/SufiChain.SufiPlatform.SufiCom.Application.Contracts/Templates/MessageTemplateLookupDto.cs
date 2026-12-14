using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Lightweight DTO for template lookup/selection
/// </summary>
public class MessageTemplateLookupDto : EntityDto<Guid>
{
    public string TemplateKey { get; set; } = string.Empty;
    public string Culture { get; set; } = string.Empty;
    public MessageChannel Channel { get; set; }
    public string ContentPreview { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
    public string? Description { get; set; }
}

