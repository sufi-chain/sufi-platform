using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.Data;
using Volo.Abp.Localization;
using TemplateManager = SufiChain.SufiPlatform.SufiCom.Templates.MessageTemplateManager;

using Volo.Abp.MultiTenancy;
namespace SufiChain.SufiPlatform.SufiCom.Application.Templates;

/// <summary>
/// Application service for message template management
/// Provides CRUD operations, rendering, and template utilities
/// </summary>
[RequiresFeature(SufiComFeatures.Names.Enable, SufiComFeatures.Names.Templates)]
[Authorize(SufiComPermissions.Admin.Templates.Default)]
public class MessageTemplateAppService : SufiApplicationService, IMessageTemplateAppService
{
    private static readonly ConcurrentDictionary<string, bool> DiscoveredTemplateContexts = new();
    private readonly IMessageTemplateRepository _templateRepository;
    private readonly TemplateManager _templateManager;
    private readonly TemplateRenderingService _renderingService;
    private readonly MessageTemplateDefinitionSeeder _templateDefinitionSeeder;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<MessageTemplateAppService> _logger;
    
    public MessageTemplateAppService(
        IMessageTemplateRepository templateRepository,
        TemplateManager templateManager,
        TemplateRenderingService renderingService,
        MessageTemplateDefinitionSeeder templateDefinitionSeeder,
        ICurrentTenant currentTenant,
        ILogger<MessageTemplateAppService> logger)
    {
        _templateRepository = templateRepository;
        _templateManager = templateManager;
        _renderingService = renderingService;
        _templateDefinitionSeeder = templateDefinitionSeeder;
        _currentTenant = currentTenant;
        _logger = logger;
        
        LocalizationResource = typeof(SufiComResource);
    }
    
    public virtual async Task<PagedResultDto<MessageTemplateListDto>> GetListAsync(GetMessageTemplatesInput input)
    {
        await EnsureDiscoveredTemplatesAsync();

        // ABP automatically handles tenant filtering in the repository
        // No need to pass tenantId - the repository uses ICurrentTenant internally
        var templates = await _templateRepository.GetListAsync(
            input.TemplateKey,
            input.Culture,
            input.Channel,
            input.IsSystem,
            input.SearchKeyword);
        
        var totalCount = templates.Count;
        
        // Apply sorting
        if (!string.IsNullOrWhiteSpace(input.Sorting))
        {
            // Simple sorting implementation
            templates = input.Sorting.Contains("desc", StringComparison.OrdinalIgnoreCase)
                ? templates.OrderByDescending(t => t.CreationTime).ToList()
                : templates.OrderBy(t => t.CreationTime).ToList();
        }
        
        // Apply paging
        var pagedTemplates = templates
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();
        
        var listDtos = ObjectMapper.Map<List<MessageTemplate>, List<MessageTemplateListDto>>(pagedTemplates);
        foreach (var item in listDtos)
        {
            item.Description = ResolveTemplateDescription(item.TemplateKey, item.Culture, item.Description);
        }
        
        return new PagedResultDto<MessageTemplateListDto>(totalCount, listDtos);
    }
    
    public virtual async Task<MessageTemplateDto> GetAsync(Guid id)
    {
        var template = await _templateRepository.GetAsync(id);
        
        return MapToDto(template);
    }
    
    public virtual async Task<MessageTemplateDto> GetByKeyAsync(string templateKey, string? culture = null)
    {
        await EnsureDiscoveredTemplatesAsync();

        var template = await _templateManager.GetResolvedTemplateAsync(templateKey, culture);
        
        return MapToDto(template);
    }
    
    [Authorize(SufiComPermissions.Admin.Templates.Create)]
    public virtual async Task<MessageTemplateDto> CreateAsync(CreateMessageTemplateDto input)
    {
        try
        {
        // Create template via manager (handles validation)
        var template = await _templateManager.CreateTemplateAsync(
            input.TemplateKey,
            input.Culture,
            input.Channel,
            input.Content,
            isSystem: false, // Tenants can't create system templates
            input.Description);
        
        // Set variables if provided
        if (input.Variables.Any())
        {
            var variables = input.Variables.Select(v => new MessageTemplateVariable(
                v.Key,
                v.Description,
                v.IsRequired,
                v.DefaultValue,
                v.SampleValue)).ToList();
            
            template.SetVariables(variables);
            template = await _templateRepository.UpdateAsync(template);
        }
        
        _logger.LogInformation(
            "Created template: Id={TemplateId}, Key={TemplateKey}, Culture={Culture}",
            template.Id, template.TemplateKey, template.Culture);
        
        return MapToDto(template);
        }
        catch (Exception ex) when (IsDuplicateTemplateKey(ex))
        {
            throw new BusinessException(SufiComDomainErrorCodes.TemplateAlreadyExists)
                .WithData("TemplateKey", input.TemplateKey)
                .WithData("Culture", input.Culture);
        }
    }
    
    [Authorize(SufiComPermissions.Admin.Templates.Edit)]
    public virtual async Task<MessageTemplateDto> UpdateAsync(Guid id, UpdateMessageTemplateDto input)
    {
        var template = await _templateRepository.GetAsync(id);
        
        // Update via manager (handles validation)
        template = await _templateManager.UpdateTemplateAsync(
            template,
            input.Content,
            input.Description);
        
        // Update variables if provided
        if (input.Variables.Any())
        {
            var variables = input.Variables.Select(v => new MessageTemplateVariable(
                v.Key,
                v.Description,
                v.IsRequired,
                v.DefaultValue,
                v.SampleValue)).ToList();
            
            template.SetVariables(variables);
        }

        template = await _templateRepository.UpdateAsync(template);
        
        _logger.LogInformation(
            "Updated template: Id={TemplateId}, Key={TemplateKey}",
            template.Id, template.TemplateKey);
        
        return MapToDto(template);
    }
    
    [Authorize(SufiComPermissions.Admin.Templates.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var template = await _templateRepository.GetAsync(id);
        
        // Delete via manager (handles validation)
        await _templateManager.DeleteTemplateAsync(template);
        
        _logger.LogInformation(
            "Deleted template: Id={TemplateId}, Key={TemplateKey}",
            template.Id, template.TemplateKey);
    }
    
    public virtual async Task<List<TemplateVariableDto>> GetAvailableVariablesAsync(string templateKey)
    {
        await EnsureDiscoveredTemplatesAsync();

        // Try to find any template with this key to get variable definitions
        var templates = await _templateRepository.GetListAsync(templateKey: templateKey);
        
        if (!templates.Any())
        {
            return new List<TemplateVariableDto>();
        }
        
        // Return variables from first template (they should be the same across cultures)
        var template = templates.First();
        var variables = template.GetVariables();
        
        return variables.Select(v => new TemplateVariableDto
        {
            Key = v.Key,
            Description = v.Description,
            IsRequired = v.IsRequired,
            DefaultValue = v.DefaultValue,
            SampleValue = v.SampleValue
        }).ToList();
    }
    
    public virtual async Task<RenderTemplateOutput> PreviewAsync(RenderTemplateInput input)
    {
        await EnsureDiscoveredTemplatesAsync();

        try
        {
            var culture = input.Culture ?? System.Globalization.CultureInfo.CurrentUICulture.Name;
            MessageTemplate? template = null;

            if (string.IsNullOrWhiteSpace(input.ContentOverride))
            {
                template = await _templateRepository.GetWithFallbackAsync(
                    input.TemplateKey,
                    culture,
                    _currentTenant.Id);
            }
            else
            {
                var templates = await _templateRepository.GetListAsync(templateKey: input.TemplateKey);
                template = templates.FirstOrDefault();
            }

            var variableSamples = (template?.GetVariables() ?? [])
                .Select(v => new TemplateVariableSample(v.Key, v.SampleValue, v.DefaultValue))
                .ToList();

            var previewData = TemplatePreviewDataBuilder.MergeSampleData(variableSamples, input.Data);
            var channel = input.Channel ?? template?.Channel ?? MessageChannel.SMS;
            var contentSource = !string.IsNullOrWhiteSpace(input.ContentOverride)
                ? input.ContentOverride
                : template?.Content ?? string.Empty;

            var renderedContent = !string.IsNullOrWhiteSpace(input.ContentOverride)
                ? await _renderingService.RenderContentAsync(contentSource, culture, previewData, input.TemplateKey)
                : await _renderingService.RenderAsync(input.TemplateKey, previewData, culture);

            var contentFormat = TemplateContentAnalyzer.DetectFormat(contentSource, channel);
            if (contentFormat == TemplateContentFormat.Html)
            {
                renderedContent = TemplateHtmlDirectionHelper.EnsureDocumentShell(renderedContent, culture);
            }

            var documentedMissing = template == null
                ? Array.Empty<string>()
                : (await _renderingService.ValidateVariablesAsync(input.TemplateKey, previewData, culture)).ToArray();
            var missingVariables = documentedMissing
                .Concat(TemplatePreviewDiagnostics.FindUnprovidedVariables(contentSource, previewData))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var subjectPreview = previewData.TryGetValue("Subject", out var subject)
                ? subject?.ToString()
                : input.TemplateKey;

            return new RenderTemplateOutput
            {
                RenderedContent = renderedContent,
                TemplateKey = input.TemplateKey,
                Culture = culture,
                CharacterCount = renderedContent.Length,
                HasMissingVariables = missingVariables.Length > 0,
                MissingVariables = missingVariables.Length > 0 ? missingVariables : null,
                ContentFormat = contentFormat,
                PlainTextPreview = TruncatePlainPreview(TemplateHtmlDirectionHelper.StripHtml(renderedContent)),
                SubjectPreview = subjectPreview
            };
        }
        catch (Exception ex) when (ex is not BusinessException)
        {
            _logger.LogError(ex, "Failed to preview template: {TemplateKey}", input.TemplateKey);
            throw;
        }
    }

    protected virtual string TruncatePlainPreview(string value, int maxLength = 120)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength] + "...";
    }
    
    [Authorize(SufiComPermissions.Admin.Templates.Create)]
    public virtual async Task<MessageTemplateDto> DuplicateAsync(Guid id, string newKey, string? newCulture = null)
    {
        var sourceTemplate = await _templateRepository.GetAsync(id);
        
        var culture = newCulture ?? sourceTemplate.Culture;
        
        var newTemplate = await _templateManager.CreateTemplateAsync(
            newKey,
            culture,
            sourceTemplate.Channel,
            sourceTemplate.Content,
            isSystem: false,
            sourceTemplate.Description);
        
        // Copy variables
        var variables = sourceTemplate.GetVariables();
        if (variables.Any())
        {
            newTemplate.SetVariables(variables);
            newTemplate = await _templateRepository.UpdateAsync(newTemplate);
        }
        
        _logger.LogInformation(
            "Duplicated template: SourceId={SourceId}, NewId={NewId}, NewKey={NewKey}",
            id, newTemplate.Id, newKey);
        
        return MapToDto(newTemplate);
    }

    [Authorize(SufiComPermissions.Admin.Templates.Edit)]
    public virtual async Task<MessageTemplateDto> CustomizeAsync(Guid id)
    {
        var sourceTemplate = await _templateRepository.GetAsync(id);

        if (!sourceTemplate.IsSystem)
        {
            return MapToDto(sourceTemplate);
        }

        sourceTemplate.MarkAsCustom();
        sourceTemplate = await _templateRepository.UpdateAsync(sourceTemplate);

        _logger.LogInformation(
            "Customized system template: Id={TemplateId}, Key={TemplateKey}, Culture={Culture}, TenantId={TenantId}",
            sourceTemplate.Id,
            sourceTemplate.TemplateKey,
            sourceTemplate.Culture,
            _currentTenant.Id);

        return MapToDto(sourceTemplate);
    }
    
    [Authorize(SufiComPermissions.Admin.Templates.ManageSystem)]
    public virtual async Task ResetToSystemDefaultAsync(string templateKey, string culture)
    {
        // Find tenant's custom template
        var tenantTemplate = await _templateRepository.FindByKeyAsync(
            templateKey,
            culture,
            _currentTenant.Id);
        
        if (tenantTemplate == null)
        {
            throw new BusinessException(SufiComDomainErrorCodes.TemplateNotFound)
                .WithData("TemplateKey", templateKey)
                .WithData("Culture", culture);
        }

        if (tenantTemplate.IsSystem)
        {
            return;
        }
        
        // Delete tenant's custom template to fall back to system default
        await _templateManager.DeleteTemplateAsync(tenantTemplate);
        
        _logger.LogInformation(
            "Reset template to system default: Key={TemplateKey}, Culture={Culture}, TenantId={TenantId}",
            templateKey, culture, _currentTenant.Id);
    }
    
    public virtual async Task<List<string>> GetAvailableCulturesAsync(string templateKey)
    {
        await EnsureDiscoveredTemplatesAsync();

        var templates = await _templateRepository.GetListAsync(templateKey: templateKey);
        
        return templates
            .Select(t => t.Culture)
            .Distinct()
            .OrderBy(c => c)
            .ToList();
    }

    public virtual async Task<List<string>> GetDistinctCulturesAsync()
    {
        await EnsureDiscoveredTemplatesAsync();

        return await _templateRepository.GetDistinctCulturesAsync();
    }
    
    public virtual async Task<PagedResultDto<MessageTemplateLookupDto>> GetLookupListAsync(GetTemplatesForLookupInput input)
    {
        await EnsureDiscoveredTemplatesAsync();

        // Get all templates with filtering
        var templates = await _templateRepository.GetListAsync(
            templateKey: null,
            culture: input.Culture,
            channel: input.Channel,
            isSystem: null,
            searchKeyword: input.SearchKeyword);
        
        var totalCount = templates.Count;
        
        // Apply sorting - default by TemplateKey
        var sortedTemplates = templates
            .OrderBy(t => t.TemplateKey)
            .ThenBy(t => t.Culture)
            .ToList();
        
        // Apply paging
        var pagedTemplates = sortedTemplates
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();
        
        // Map to lightweight lookup DTOs
        var lookupDtos = pagedTemplates.Select(t => new MessageTemplateLookupDto
        {
            Id = t.Id,
            TemplateKey = t.TemplateKey,
            Culture = t.Culture,
            Channel = t.Channel,
            ContentPreview = t.Content.Length > 100 ? t.Content.Substring(0, 100) + "..." : t.Content,
            IsSystem = t.IsSystem,
            Description = ResolveTemplateDescription(t.TemplateKey, t.Culture, t.Description)
        }).ToList();
        
        return new PagedResultDto<MessageTemplateLookupDto>(totalCount, lookupDtos);
    }
    
    /// <summary>
    /// Map entity to DTO using AutoMapper
    /// </summary>
    protected virtual MessageTemplateDto MapToDto(MessageTemplate template)
    {
        var dto = ObjectMapper.Map<MessageTemplate, MessageTemplateDto>(template);
        dto.Description = ResolveTemplateDescription(dto.TemplateKey, dto.Culture, dto.Description);
        return dto;
    }

    protected virtual string? ResolveTemplateDescription(string templateKey, string culture, string? fallbackDescription)
    {
        if (string.IsNullOrWhiteSpace(templateKey))
        {
            return fallbackDescription;
        }

        using (CultureHelper.Use(culture))
        {
            var localizationKey = $"TextTemplate:{templateKey}:Description";
            var localized = L[localizationKey].Value;

            return string.IsNullOrWhiteSpace(localized) || string.Equals(localized, localizationKey, StringComparison.Ordinal)
                ? fallbackDescription
                : localized;
        }
    }

    protected virtual async Task EnsureDiscoveredTemplatesAsync()
    {
        var contextKey = _currentTenant.Id?.ToString("N") ?? "host";
        if (!DiscoveredTemplateContexts.TryAdd(contextKey, true))
        {
            return;
        }

        try
        {
            await _templateDefinitionSeeder.SeedAsync(new DataSeedContext(_currentTenant.Id));
        }
        catch
        {
            DiscoveredTemplateContexts.TryRemove(contextKey, out _);
            throw;
        }
    }

    private static bool IsDuplicateTemplateKey(Exception exception)
    {
        var sawConstraint = false;
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current is BusinessException)
            {
                return false;
            }

            var name = current.GetType().Name;
            if (name is "DbUpdateException" or "MongoWriteException" or "MongoBulkWriteException")
            {
                sawConstraint = true;
            }

            var text = current.Message;
            if (text.Contains("duplicate", StringComparison.OrdinalIgnoreCase)
                || text.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase)
                || text.Contains("E11000", StringComparison.Ordinal))
            {
                sawConstraint = true;
            }
        }

        return sawConstraint;
    }
}
