using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Rendered preview of a notification template for the composer.
/// </summary>
public class NotificationPreviewDto
{
    public string RenderedContent { get; set; } = string.Empty;

    public string TemplateKey { get; set; } = string.Empty;

    public string Culture { get; set; } = string.Empty;

    public int CharacterCount { get; set; }

    public bool HasMissingVariables { get; set; }

    public List<string> MissingVariables { get; set; } = new();

    public string? SubjectPreview { get; set; }

    public string? PlainTextPreview { get; set; }
}
