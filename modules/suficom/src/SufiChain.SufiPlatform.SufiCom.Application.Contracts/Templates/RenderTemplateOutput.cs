namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Output from template rendering
/// </summary>
public class RenderTemplateOutput
{
    public string RenderedContent { get; set; } = string.Empty;
    public string TemplateKey { get; set; } = string.Empty;
    public string Culture { get; set; } = string.Empty;
    public int CharacterCount { get; set; }
    public bool HasMissingVariables { get; set; }
    public string[]? MissingVariables { get; set; }
    public TemplateContentFormat ContentFormat { get; set; }
    public string? PlainTextPreview { get; set; }
    public string? SubjectPreview { get; set; }
}

