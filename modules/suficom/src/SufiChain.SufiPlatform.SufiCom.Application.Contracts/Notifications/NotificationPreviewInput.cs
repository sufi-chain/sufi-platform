using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Input for rendering a composer preview without sending.
/// </summary>
public class NotificationPreviewInput
{
    [Required]
    [StringLength(256)]
    public string TemplateName { get; set; } = string.Empty;

    public Dictionary<string, object> TemplateData { get; set; } = new();

    [StringLength(10)]
    public string? Culture { get; set; }
}
