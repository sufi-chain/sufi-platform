using System.Collections.Generic;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Template definition for module registration
/// Allows modules to declare their templates in code
/// </summary>
public class MessageTemplateDefinition
{
    /// <summary>
    /// Template key (e.g., "QueueManager.TurnAssignment")
    /// </summary>
    public string Key { get; set; } = string.Empty;
    
    /// <summary>
    /// Message channel
    /// </summary>
    public MessageChannel Channel { get; set; }
    
    /// <summary>
    /// Localized content: culture code → content
    /// </summary>
    public Dictionary<string, string> LocalizedContents { get; set; } = new();
    
    /// <summary>
    /// Variable definitions for documentation
    /// </summary>
    public List<TemplateVariableDefinition> Variables { get; set; } = new();
    
    /// <summary>
    /// Human-readable description
    /// </summary>
    public string? Description { get; set; }
}

/// <summary>
/// Variable definition for template registration
/// </summary>
public class TemplateVariableDefinition
{
    public string Key { get; set; }
    public string Description { get; set; }
    public bool IsRequired { get; set; }
    public string? DefaultValue { get; set; }
    public string? SampleValue { get; set; }
    
    public TemplateVariableDefinition(
        string key,
        string description,
        bool isRequired = false,
        string? defaultValue = null,
        string? sampleValue = null)
    {
        Key = Check.NotNullOrWhiteSpace(key, nameof(key));
        Description = Check.NotNullOrWhiteSpace(description, nameof(description));
        IsRequired = isRequired;
        DefaultValue = defaultValue;
        SampleValue = sampleValue;
    }
}

