using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Input for template rendering/preview
/// </summary>
public class RenderTemplateInput
{
    [Required]
    [StringLength(256)]
    public string TemplateKey { get; set; } = string.Empty;

    public Dictionary<string, object> Data { get; set; } = new();

    [StringLength(10)]
    public string? Culture { get; set; }

    /// <summary>
    /// Draft content from the editor; when set, body is rendered from this instead of the stored template.
    /// </summary>
    public string? ContentOverride { get; set; }

    public MessageChannel? Channel { get; set; }
}

