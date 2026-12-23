using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Scriban.Syntax;
using SufiChain.SufiPlatform.SufiCom.Templates;
using SufiChain.SufiPlatform;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.TextTemplating;
using Volo.Abp;

using Volo.Abp.MultiTenancy;
namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Service for rendering message templates with variable substitution and localization
/// </summary>
[RemoteService(false)]
public class TemplateRenderingService : SufiApplicationService
{
    private readonly IMessageTemplateRepository _templateRepository;
    private readonly ITemplateRenderer _templateRenderer;
    private readonly ICurrentTenant _currentTenant;
    private readonly IEnumerable<IMessageTemplateGlobalContextContributor> _globalContextContributors;
    private readonly SufiComDraftTemplateRenderer _draftRenderer;
    private readonly ILogger<TemplateRenderingService> _logger;

    public TemplateRenderingService(
        IMessageTemplateRepository templateRepository,
        ITemplateRenderer templateRenderer,
        ICurrentTenant currentTenant,
        IEnumerable<IMessageTemplateGlobalContextContributor> globalContextContributors,
        SufiComDraftTemplateRenderer draftRenderer,
        ILogger<TemplateRenderingService> logger)
    {
        _templateRepository = templateRepository;
        _templateRenderer = templateRenderer;
        _currentTenant = currentTenant;
        _globalContextContributors = globalContextContributors;
        _draftRenderer = draftRenderer;
        _logger = logger;
    }

    public virtual async Task<string> RenderAsync(
        string templateKey,
        Dictionary<string, object>? data = null,
        string? culture = null)
    {
        culture ??= System.Globalization.CultureInfo.CurrentUICulture.Name;

        var template = await _templateRepository.GetWithFallbackAsync(
            templateKey,
            culture,
            _currentTenant.Id);

        if (template == null)
        {
            _logger.LogWarning(
                "Template not found for requested culture: Key={TemplateKey}, Culture={Culture}, TenantId={TenantId}. Trying any available culture...",
                templateKey, culture, _currentTenant.Id);

            var templates = await _templateRepository.GetListAsync(templateKey: templateKey);

            if (templates.Any())
            {
                template = templates.First();
                _logger.LogInformation(
                    "Using fallback template culture '{FallbackCulture}' for Key={TemplateKey} (requested culture was '{RequestedCulture}')",
                    template.Culture, templateKey, culture);
            }
            else
            {
                _logger.LogError(
                    "Template not found in any culture: Key={TemplateKey}, TenantId={TenantId}. Returning template key as fallback.",
                    templateKey, _currentTenant.Id);

                return templateKey;
            }
        }

        data = MergeDefaultValues(template, data);

        try
        {
            template.ValidateVariables(data);
        }
        catch (BusinessException ex)
        {
            _logger.LogWarning(ex,
                "Template variable validation failed for {TemplateKey}. Continuing with available data.",
                templateKey);
        }

        TemplatePreviewDiagnostics.ThrowIfInvalid(template.Content);
        var globalContext = await BuildGlobalContextAsync(templateKey, culture, data);

        string content;
        try
        {
            content = await _templateRenderer.RenderAsync(
                template.TemplateKey,
                data,
                template.Culture,
                globalContext);
        }
        catch (ScriptRuntimeException ex)
        {
            throw TemplatePreviewDiagnostics.RuntimeFailure(ex);
        }

        _logger.LogDebug(
            "Rendered template: Key={TemplateKey}, Culture={Culture}, Length={Length}",
            templateKey, template.Culture, content.Length);

        return content;
    }

    public virtual async Task<string> RenderContentAsync(
        string content,
        string? culture,
        Dictionary<string, object>? data,
        string? templateKey = null)
    {
        culture ??= System.Globalization.CultureInfo.CurrentUICulture.Name;
        var normalizedContent = TemplateContentAnalyzer.NormalizeLegacySyntax(content);
        TemplatePreviewDiagnostics.ThrowIfInvalid(normalizedContent);
        var globalContext = await BuildGlobalContextAsync(templateKey, culture, data);

        try
        {
            return await _draftRenderer.RenderDraftAsync(normalizedContent, culture, globalContext);
        }
        catch (ScriptRuntimeException ex)
        {
            throw TemplatePreviewDiagnostics.RuntimeFailure(ex);
        }
    }

    public virtual async Task<List<string>> ValidateVariablesAsync(
        string templateKey,
        Dictionary<string, object>? data,
        string? culture = null)
    {
        culture ??= System.Globalization.CultureInfo.CurrentUICulture.Name;

        var template = await _templateRepository.GetWithFallbackAsync(
            templateKey,
            culture,
            _currentTenant.Id);

        if (template == null)
        {
            return new List<string>();
        }

        return template.GetVariables()
            .Where(variable => variable.IsRequired)
            .Where(variable => data == null || !data.ContainsKey(variable.Key) || data[variable.Key] == null)
            .Select(variable => variable.Key)
            .ToList();
    }

    protected virtual Dictionary<string, object> MergeDefaultValues(
        MessageTemplate template,
        Dictionary<string, object>? data)
    {
        var merged = data == null
            ? new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object>(data, StringComparer.OrdinalIgnoreCase);

        foreach (var variable in template.GetVariables())
        {
            if (!merged.ContainsKey(variable.Key) && !string.IsNullOrWhiteSpace(variable.DefaultValue))
            {
                merged[variable.Key] = variable.DefaultValue;
            }
        }

        return merged;
    }

    protected virtual async Task<Dictionary<string, object>> BuildGlobalContextAsync(
        string? templateKey,
        string culture,
        Dictionary<string, object>? data)
    {
        var globalContext = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (data != null)
        {
            foreach (var pair in data)
            {
                globalContext[pair.Key] = TemplatePreviewDiagnostics.CoerceValue(pair.Value);
            }
        }

        var contributionContext = new MessageTemplateGlobalContextContributionContext
        {
            Culture = culture,
            TemplateKey = templateKey
        };

        foreach (var contributor in _globalContextContributors)
        {
            await contributor.ContributeAsync(contributionContext);
        }

        foreach (var pair in contributionContext.GlobalContext)
        {
            globalContext[pair.Key] = pair.Value;
        }

        return globalContext;
    }

}
