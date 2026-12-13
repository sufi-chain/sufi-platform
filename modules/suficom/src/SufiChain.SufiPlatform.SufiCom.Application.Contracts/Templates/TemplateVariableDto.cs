namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// DTO for template variable documentation
/// </summary>
public class TemplateVariableDto
{
    public string Key { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public string? DefaultValue { get; set; }
    public string? SampleValue { get; set; }
}

