using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Application service interface for message template management
/// </summary>
public interface IMessageTemplateAppService : IApplicationService
{
    /// <summary>
    /// Get paginated list of templates with filtering
    /// </summary>
    Task<PagedResultDto<MessageTemplateListDto>> GetListAsync(GetMessageTemplatesInput input);
    
    /// <summary>
    /// Get template by ID
    /// </summary>
    Task<MessageTemplateDto> GetAsync(Guid id);
    
    /// <summary>
    /// Get template by key and culture with fallback resolution
    /// </summary>
    Task<MessageTemplateDto> GetByKeyAsync(string templateKey, string? culture = null);
    
    /// <summary>
    /// Create a new template
    /// </summary>
    Task<MessageTemplateDto> CreateAsync(CreateMessageTemplateDto input);
    
    /// <summary>
    /// Update existing template
    /// </summary>
    Task<MessageTemplateDto> UpdateAsync(Guid id, UpdateMessageTemplateDto input);
    
    /// <summary>
    /// Delete template
    /// </summary>
    Task DeleteAsync(Guid id);
    
    /// <summary>
    /// Get available variables for a template key
    /// </summary>
    Task<List<TemplateVariableDto>> GetAvailableVariablesAsync(string templateKey);
    
    /// <summary>
    /// Preview/render template with sample data
    /// </summary>
    Task<RenderTemplateOutput> PreviewAsync(RenderTemplateInput input);
    
    /// <summary>
    /// Duplicate template with new key
    /// </summary>
    Task<MessageTemplateDto> DuplicateAsync(Guid id, string newKey, string? newCulture = null);

    /// <summary>
    /// Create an editable custom override from a system template.
    /// </summary>
    Task<MessageTemplateDto> CustomizeAsync(Guid id);
    
    /// <summary>
    /// Reset tenant template to system default
    /// </summary>
    Task ResetToSystemDefaultAsync(string templateKey, string culture);
    
    /// <summary>
    /// Get all cultures that have templates for a given key
    /// </summary>
    Task<List<string>> GetAvailableCulturesAsync(string templateKey);

    /// <summary>
    /// Get distinct culture codes used by templates in the current tenant context.
    /// </summary>
    Task<List<string>> GetDistinctCulturesAsync();
    
    /// <summary>
    /// Get templates optimized for lookup/selection component
    /// </summary>
    Task<PagedResultDto<MessageTemplateLookupDto>> GetLookupListAsync(GetTemplatesForLookupInput input);
}
