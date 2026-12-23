using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Message template entity for multi-channel communication
/// Supports SMS, Email, Telegram, Voice, Push notifications
/// Multi-tenant with system-level defaults
/// </summary>
public class MessageTemplate : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    /// <summary>
    /// Tenant ID (null for system-level templates)
    /// </summary>
    public virtual Guid? TenantId { get; protected set; }
    
    /// <summary>
    /// Unique template key (e.g., "QueueManager.TurnAssignment")
    /// </summary>
    public virtual string TemplateKey { get; protected set; }
    
    /// <summary>
    /// Culture code (e.g., "en", "fa", "pt-BR")
    /// </summary>
    public virtual string Culture { get; protected set; }
    
    /// <summary>
    /// Message channel (SMS, Email, Telegram, Voice, Push)
    /// </summary>
    public virtual MessageChannel Channel { get; protected set; }
    
    /// <summary>
    /// Template content with {VariableName} placeholders
    /// </summary>
    public virtual string Content { get; protected set; }
    
    /// <summary>
    /// Whether this is a system-level template (immutable by tenants)
    /// </summary>
    public virtual bool IsSystem { get; protected set; }
    
    /// <summary>
    /// Human-readable description of the template
    /// </summary>
    public virtual string? Description { get; protected set; }
    
    /// <summary>
    /// JSON-serialized list of MessageTemplateVariable
    /// Documents available variables and their requirements
    /// </summary>
    public virtual string? VariablesJson { get; protected set; }
    
    protected MessageTemplate()
    {
        TemplateKey = string.Empty;
        Culture = string.Empty;
        Content = string.Empty;
    }
    
    public MessageTemplate(
        Guid id,
        string templateKey,
        string culture,
        MessageChannel channel,
        string content,
        bool isSystem = false,
        Guid? tenantId = null)
        : base(id)
    {
        TemplateKey = Check.NotNullOrWhiteSpace(templateKey, nameof(templateKey));
        Culture = Check.NotNullOrWhiteSpace(culture, nameof(culture));
        Channel = channel;
        Content = Check.NotNullOrWhiteSpace(content, nameof(content));
        IsSystem = isSystem;
        TenantId = tenantId;
    }
    
    /// <summary>
    /// Update template content
    /// </summary>
    public virtual void SetContent(string content)
    {
        Content = Check.NotNullOrWhiteSpace(content, nameof(content));
    }

    public virtual void SetDescription(string? description)
    {
        Description = description;
    }
    
    /// <summary>
    /// Set template variables documentation
    /// </summary>
    public virtual void SetVariables(List<MessageTemplateVariable> variables)
    {
        Check.NotNull(variables, nameof(variables));
        VariablesJson = JsonSerializer.Serialize(variables);
    }
    
    /// <summary>
    /// Get template variables
    /// </summary>
    public virtual List<MessageTemplateVariable> GetVariables()
    {
        if (string.IsNullOrWhiteSpace(VariablesJson))
        {
            return new List<MessageTemplateVariable>();
        }
        
        try
        {
            return JsonSerializer.Deserialize<List<MessageTemplateVariable>>(VariablesJson)
                   ?? new List<MessageTemplateVariable>();
        }
        catch
        {
            return new List<MessageTemplateVariable>();
        }
    }
    
    /// <summary>
    /// Validate that required variables are present in data
    /// </summary>
    public virtual void ValidateVariables(Dictionary<string, object>? data)
    {
        var variables = GetVariables();
        var requiredVariables = variables.Where(v => v.IsRequired).ToList();
        
        if (!requiredVariables.Any())
        {
            return;
        }
        
        var missingVariables = new List<string>();
        
        foreach (var variable in requiredVariables)
        {
            if (data == null || !data.ContainsKey(variable.Key) || data[variable.Key] == null)
            {
                missingVariables.Add(variable.Key);
            }
        }
        
        if (missingVariables.Any())
        {
            throw new BusinessException(SufiComDomainErrorCodes.TemplateVariableMissing)
                .WithData("TemplateKey", TemplateKey)
                .WithData("MissingVariables", string.Join(", ", missingVariables));
        }
    }
    
    /// <summary>
    /// Mark as system template
    /// </summary>
    internal void MarkAsSystem()
    {
        IsSystem = true;
        TenantId = null;
    }

    public virtual void MarkAsCustom()
    {
        IsSystem = false;
    }
}
