using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Domain service for managing message templates
/// Handles business logic, validation, and template lifecycle
/// All methods virtual for extensibility
/// </summary>
public class MessageTemplateManager : DomainService
{
    private readonly IMessageTemplateRepository _repository;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<MessageTemplateManager> _logger;
    
    public MessageTemplateManager(
        IMessageTemplateRepository repository,
        ICurrentTenant currentTenant,
        ILogger<MessageTemplateManager> logger)
    {
        _repository = repository;
        _currentTenant = currentTenant;
        _logger = logger;
    }
    
    /// <summary>
    /// Create a new template with validation
    /// Template automatically belongs to current context (host or tenant) via ABP's IMultiTenant
    /// </summary>
    public virtual async Task<MessageTemplate> CreateTemplateAsync(
        string templateKey,
        string culture,
        MessageChannel channel,
        string content,
        bool isSystem = false,
        string? description = null)
    {
        await ValidateTemplateKeyAsync(templateKey);
        
        // Template automatically belongs to current context
        // ABP sets TenantId based on _currentTenant.Id automatically
        var tenantId = _currentTenant.Id;
        
        // Check uniqueness: templateKey + culture (within current context)
        var exists = await _repository.ExistsAsync(templateKey, culture, tenantId);
        if (exists)
        {
            throw new BusinessException(SufiComDomainErrorCodes.TemplateAlreadyExists)
                .WithData("TemplateKey", templateKey)
                .WithData("Culture", culture)
                .WithData("TenantId", tenantId);
        }
        
        var template = new MessageTemplate(
            GuidGenerator.Create(),
            templateKey,
            culture,
            channel,
            content,
            isSystem,  // Just a flag indicating if it's a default/unmodified template
            tenantId);
        
        if (!string.IsNullOrWhiteSpace(description))
        {
            template.SetDescription(description);
        }
        
        _logger.LogInformation(
            "Creating template: Key={TemplateKey}, Culture={Culture}, Channel={Channel}, IsSystem={IsSystem}, TenantId={TenantId}",
            templateKey, culture, channel, isSystem, tenantId);
        
        return await _repository.InsertAsync(template);
    }
    
    /// <summary>
    /// Update template content and metadata
    /// When a tenant modifies a default template (isSystem=true), it becomes customized (isSystem=false)
    /// </summary>
    public virtual async Task<MessageTemplate> UpdateTemplateAsync(
        MessageTemplate template,
        string content,
        string? description = null)
    {
        Check.NotNull(template, nameof(template));
        
        template.SetContent(content);
        
        if (description != null)
        {
            template.SetDescription(description);
        }
        
        template.MarkAsCustom();
        
        _logger.LogInformation(
            "Updating template: Id={TemplateId}, Key={TemplateKey}",
            template.Id, template.TemplateKey);

        return template;
    }
    
    /// <summary>
    /// Delete template
    /// Tenant can delete any of their own templates
    /// </summary>
    public virtual async Task DeleteTemplateAsync(MessageTemplate template)
    {
        Check.NotNull(template, nameof(template));

        if (template.IsSystem)
        {
            throw new BusinessException(SufiComDomainErrorCodes.SystemTemplateCannotBeModified)
                .WithData("TemplateKey", template.TemplateKey);
        }
        
        _logger.LogInformation(
            "Deleting template: Id={TemplateId}, Key={TemplateKey}, IsSystem={IsSystem}",
            template.Id, template.TemplateKey, template.IsSystem);
        
        await _repository.DeleteAsync(template);
    }
    
    /// <summary>
    /// Get resolved template for current context (host or tenant) with culture fallback
    /// ABP automatically filters by TenantId
    /// Culture fallback: exact culture → parent culture (pt-BR → pt) → English (en)
    /// </summary>
    public virtual async Task<MessageTemplate> GetResolvedTemplateAsync(
        string templateKey,
        string? culture = null)
    {
        // Use current culture if not specified
        culture ??= System.Globalization.CultureInfo.CurrentUICulture.Name;
        
        // Repository uses ABP filtering - only searches current context
        var template = await _repository.GetWithFallbackAsync(
            templateKey,
            culture,
            _currentTenant.Id);
        
        if (template == null)
        {
            _logger.LogWarning(
                "Template not found: Key={TemplateKey}, Culture={Culture}, TenantId={TenantId}",
                templateKey, culture, _currentTenant.Id);
            
            throw new BusinessException(SufiComDomainErrorCodes.TemplateNotFound)
                .WithData("TemplateKey", templateKey)
                .WithData("Culture", culture);
        }
        
        return template;
    }
    
    /// <summary>
    /// Validate template key format
    /// Convention: ModuleName.Purpose (e.g., "QueueManager.TurnAssignment")
    /// </summary>
    protected virtual Task ValidateTemplateKeyAsync(string templateKey)
    {
        if (string.IsNullOrWhiteSpace(templateKey))
        {
            throw new BusinessException(SufiComDomainErrorCodes.InvalidTemplateKey);
        }
        
        // Basic validation: no invalid characters
        if (templateKey.Contains(" ") || templateKey.Contains("\t") || templateKey.Contains("\n"))
        {
            throw new BusinessException(SufiComDomainErrorCodes.InvalidTemplateKey)
                .WithData("TemplateKey", templateKey);
        }
        
        return Task.CompletedTask;
    }
}
