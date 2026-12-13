using System;
using Volo.Abp;
using Volo.Abp.Domain.Values;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Value object representing a template variable definition
/// Documents the available variables and their requirements
/// </summary>
public class MessageTemplateVariable : ValueObject
{
    /// <summary>
    /// Variable key (e.g., "TurnNumber", "CustomerName")
    /// </summary>
    public string Key { get; private set; }
    
    /// <summary>
    /// Human-readable description of the variable
    /// </summary>
    public string Description { get; private set; }
    
    /// <summary>
    /// Whether this variable is required for rendering
    /// </summary>
    public bool IsRequired { get; private set; }
    
    /// <summary>
    /// Default value to use if not provided
    /// </summary>
    public string? DefaultValue { get; private set; }
    
    /// <summary>
    /// Sample value for preview/testing
    /// </summary>
    public string? SampleValue { get; private set; }
    
    protected MessageTemplateVariable()
    {
        Key = string.Empty;
        Description = string.Empty;
    }
    
    public MessageTemplateVariable(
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
    
    protected override System.Collections.Generic.IEnumerable<object?> GetAtomicValues()
    {
        yield return Key;
        yield return Description;
        yield return IsRequired;
        yield return DefaultValue;
        yield return SampleValue;
    }
}

