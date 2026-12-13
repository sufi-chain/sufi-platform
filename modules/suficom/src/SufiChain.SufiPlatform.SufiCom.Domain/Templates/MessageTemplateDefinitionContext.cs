using System.Collections.Generic;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Context for template definition registration
/// </summary>
public class MessageTemplateDefinitionContext
{
    private readonly List<MessageTemplateDefinition> _definitions = new();
    
    /// <summary>
    /// All registered template definitions
    /// </summary>
    public IReadOnlyList<MessageTemplateDefinition> Definitions => _definitions;
    
    /// <summary>
    /// Add a template definition
    /// </summary>
    public void Add(MessageTemplateDefinition definition)
    {
        Check.NotNull(definition, nameof(definition));
        Check.NotNullOrWhiteSpace(definition.Key, nameof(definition.Key));
        
        _definitions.Add(definition);
    }
}

