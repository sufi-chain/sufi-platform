using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.TextTemplating;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.Reflection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Seeds default templates for HOST and TENANTS from all MessageTemplateDefinitionProvider implementations
/// Automatically discovers providers across all loaded modules - NO manual registration needed
/// 
/// Complete isolation:
/// - Host has its own templates (TenantId == null)
/// - Each tenant has its own templates (TenantId != null)
/// - No sharing between host and tenants - each context is independent
/// - Both get default templates seeded, can add custom ones
/// </summary>
public class MessageTemplateDefinitionSeeder : IDataSeedContributor, ITransientDependency
{
    private static readonly string[] PrimaryCultureNames = ["en", "fa", "ar", "es"];

    private readonly IMessageTemplateRepository _templateRepository;
    private readonly MessageTemplateManager _templateManager;
    private readonly ILogger<MessageTemplateDefinitionSeeder> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IStaticTemplateDefinitionStore _staticTemplateDefinitionStore;
    private readonly TemplateContentFileProvider _templateContentFileProvider;
    private readonly ICurrentTenant _currentTenant;
    private readonly IStringLocalizer<SufiComResource> _localizer;
    
    public MessageTemplateDefinitionSeeder(
        IMessageTemplateRepository templateRepository,
        MessageTemplateManager templateManager,
        ILogger<MessageTemplateDefinitionSeeder> logger,
        IServiceProvider serviceProvider,
        IStaticTemplateDefinitionStore staticTemplateDefinitionStore,
        TemplateContentFileProvider templateContentFileProvider,
        ICurrentTenant currentTenant,
        IStringLocalizer<SufiComResource> localizer)
    {
        _templateRepository = templateRepository;
        _templateManager = templateManager;
        _logger = logger;
        _serviceProvider = serviceProvider;
        _staticTemplateDefinitionStore = staticTemplateDefinitionStore;
        _templateContentFileProvider = templateContentFileProvider;
        _currentTenant = currentTenant;
        _localizer = localizer;
    }
    
    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using var tenantScope = _currentTenant.Change(context.TenantId);

        // Seed templates for both HOST and TENANTS - complete isolation
        // Each context (host or tenant) gets its own independent copy of default templates
        // No sharing - host and tenants can customize templates without affecting each other

        if (context.TenantId.HasValue)
        {
            _logger.LogInformation("Starting template seeding for Tenant: {TenantId}...", context.TenantId);
        }
        else
        {
            _logger.LogInformation("Starting template seeding for HOST...");
        }
        
        // Auto-discover all MessageTemplateDefinitionProvider implementations across all loaded assemblies
        var providerTypes = DiscoverTemplateProviders();
        
        var seededCount = 0;
        var skippedCount = 0;

        if (providerTypes.Count > 0)
        {
            _logger.LogInformation("Auto-discovered {ProviderCount} template provider(s): {ProviderNames}",
                providerTypes.Count,
                string.Join(", ", providerTypes.Select(t => t.Name)));

            // Collect all template definitions from discovered providers
            var definitionContext = new MessageTemplateDefinitionContext();

            foreach (var providerType in providerTypes)
            {
                try
                {
                    _logger.LogDebug("Loading template definitions from {ProviderType}...", providerType.FullName);

                    // Create instance (providers should have parameterless constructor)
                    var provider = Activator.CreateInstance(providerType) as MessageTemplateDefinitionProvider;

                    if (provider != null)
                    {
                        provider.Define(definitionContext);
                        _logger.LogInformation("✓ Loaded definitions from {ProviderType}", providerType.Name);
                    }
                    else
                    {
                        _logger.LogWarning("Could not create instance of {ProviderType}", providerType.Name);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to load template definitions from {ProviderType}", providerType.Name);
                }
            }

            if (definitionContext.Definitions.Count == 0)
            {
                _logger.LogWarning("No template definitions were collected from providers.");
            }
            else
            {
                _logger.LogInformation("Collected {DefinitionCount} template definition(s) from providers", definitionContext.Definitions.Count);

                // Determine context name once for logging
                var contextName = context.TenantId.HasValue ? $"tenant {context.TenantId}" : "host";

                // Seed each template definition for this context
                foreach (var definition in definitionContext.Definitions)
                {
                    foreach (var localizedContent in CompletePrimaryCultures(definition.LocalizedContents))
                    {
                        var culture = localizedContent.Key;
                        var content = localizedContent.Value;

                        try
                        {
                            // Check if template already exists for THIS CONTEXT (host or tenant)
                            var exists = await _templateRepository.ExistsAsync(
                                definition.Key,
                                culture,
                                context.TenantId);

                            if (exists)
                            {
                                await RefreshSystemTemplateFromDefinitionAsync(
                                    definition,
                                    culture,
                                    content,
                                    context.TenantId);

                                _logger.LogDebug(
                                    "Template already exists for {Context}, skipping create: {TemplateKey} ({Culture})",
                                    contextName, definition.Key, culture);
                                skippedCount++;
                                continue;
                            }

                            // Create template for this context (host or tenant)
                            // isSystem=true means it's a default/unmodified template
                            var template = await _templateManager.CreateTemplateAsync(
                                definition.Key,
                                culture,
                                definition.Channel,
                                content,
                                isSystem: true,  // Marks as default/unmodified
                                definition.Description);

                            // Set variables if provided
                            if (definition.Variables != null && definition.Variables.Any())
                            {
                                var variables = definition.Variables.Select(v => new MessageTemplateVariable(
                                    v.Key,
                                    v.Description,
                                    v.IsRequired,
                                    v.DefaultValue,
                                    v.SampleValue)).ToList();

                                template.SetVariables(variables);
                                await _templateRepository.UpdateAsync(template);
                            }

                            _logger.LogInformation(
                                "Seeded template for {Context}: {TemplateKey} ({Culture}, {Channel})",
                                contextName, definition.Key, culture, definition.Channel);

                            seededCount++;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex,
                                "Failed to seed template for {Context}: {TemplateKey} ({Culture})",
                                contextName, definition.Key, culture);
                        }
                    }
                }
            }
        }
        else
        {
            _logger.LogInformation("No MessageTemplateDefinitionProvider implementations found.");
            _logger.LogInformation("To add templates: Create a class inheriting from MessageTemplateDefinitionProvider in your module's Domain layer.");
        }

        var staticSeedResult = await SeedStaticTextTemplatesAsync(context);
        seededCount += staticSeedResult.SeededCount;
        skippedCount += staticSeedResult.SkippedCount;

        var contextNameForSummary = context.TenantId.HasValue ? $"tenant {context.TenantId}" : "host";
        _logger.LogInformation(
            "Template seeding completed for {Context}: {SeededCount} seeded, {SkippedCount} skipped",
            contextNameForSummary, seededCount, skippedCount);
    }

    protected virtual async Task<(int SeededCount, int SkippedCount)> SeedStaticTextTemplatesAsync(DataSeedContext context)
    {
        var contextName = context.TenantId.HasValue ? $"tenant {context.TenantId}" : "host";
        var seededCount = 0;
        var skippedCount = 0;

        var staticDefinitions = (await _staticTemplateDefinitionStore.GetAllAsync())
            .Where(definition => !string.IsNullOrWhiteSpace(definition.GetVirtualFilePathOrNull()))
            .ToList();

        if (staticDefinitions.Count == 0)
        {
            _logger.LogInformation("No static .tpl text template definitions found for {Context}.", contextName);
            return (seededCount, skippedCount);
        }

        _logger.LogInformation(
            "Discovered {TemplateCount} static .tpl text template definition(s) for {Context}.",
            staticDefinitions.Count,
            contextName);

        foreach (var definition in staticDefinitions)
        {
            IReadOnlyList<(string Culture, string Content)> localizedContents;

            try
            {
                localizedContents = CompletePrimaryCultures(await GetStaticTemplateContentsAsync(definition));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read static template content: {TemplateName}", definition.Name);
                continue;
            }

            foreach (var localizedContent in localizedContents)
            {
                try
                {
                    var exists = await _templateRepository.ExistsAsync(
                        definition.Name,
                        localizedContent.Culture,
                        context.TenantId);

                    if (exists)
                    {
                        await RefreshStaticSystemTemplateAsync(
                            definition.Name,
                            localizedContent.Culture,
                            localizedContent.Content,
                            context.TenantId,
                            GetStaticTemplateDescription(definition, localizedContent.Culture));

                        _logger.LogDebug(
                            "Static template already exists for {Context}, skipping create: {TemplateKey} ({Culture})",
                            contextName,
                            definition.Name,
                            localizedContent.Culture);
                        skippedCount++;
                        continue;
                    }

                    await _templateManager.CreateTemplateAsync(
                        definition.Name,
                        localizedContent.Culture,
                        InferMessageChannel(definition),
                        localizedContent.Content,
                        isSystem: true,
                        GetStaticTemplateDescription(definition, localizedContent.Culture));

                    _logger.LogInformation(
                        "Seeded static .tpl template for {Context}: {TemplateKey} ({Culture})",
                        contextName,
                        definition.Name,
                        localizedContent.Culture);

                    seededCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to seed static .tpl template for {Context}: {TemplateKey} ({Culture})",
                        contextName,
                        definition.Name,
                        localizedContent.Culture);
                }
            }
        }

        return (seededCount, skippedCount);
    }

    protected virtual async Task<IReadOnlyList<(string Culture, string Content)>> GetStaticTemplateContentsAsync(
        TemplateDefinition definition)
    {
        var files = await _templateContentFileProvider.GetFilesAsync(definition);

        return files
            .Where(file => !string.IsNullOrWhiteSpace(file.FileContent))
            .Select(file => (
                Culture: GetCultureName(definition, file.FileName, files.Count),
                Content: file.FileContent))
            .ToList();
    }

    protected virtual IReadOnlyList<KeyValuePair<string, string>> CompletePrimaryCultures(
        IReadOnlyDictionary<string, string> localizedContents)
    {
        if (localizedContents.Count == 0)
        {
            return [];
        }

        var completedContents = new Dictionary<string, string>(localizedContents, StringComparer.OrdinalIgnoreCase);
        var fallbackContent = GetFallbackContent(completedContents);

        foreach (var cultureName in PrimaryCultureNames)
        {
            if (!completedContents.ContainsKey(cultureName))
            {
                completedContents[cultureName] = fallbackContent;
            }
        }

        return completedContents
            .OrderBy(content => GetPrimaryCultureOrder(content.Key))
            .ThenBy(content => content.Key)
            .ToList();
    }

    protected virtual IReadOnlyList<(string Culture, string Content)> CompletePrimaryCultures(
        IReadOnlyList<(string Culture, string Content)> localizedContents)
    {
        if (localizedContents.Count == 0)
        {
            return [];
        }

        var completedContents = localizedContents
            .GroupBy(content => content.Culture, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                content => content.Key,
                content => content.First().Content,
                StringComparer.OrdinalIgnoreCase);
        var fallbackContent = GetFallbackContent(completedContents);

        foreach (var cultureName in PrimaryCultureNames)
        {
            if (!completedContents.ContainsKey(cultureName))
            {
                completedContents[cultureName] = fallbackContent;
            }
        }

        return completedContents
            .OrderBy(content => GetPrimaryCultureOrder(content.Key))
            .ThenBy(content => content.Key)
            .Select(content => (content.Key, content.Value))
            .ToList();
    }

    protected virtual string GetFallbackContent(IReadOnlyDictionary<string, string> localizedContents)
    {
        foreach (var cultureName in PrimaryCultureNames)
        {
            if (localizedContents.TryGetValue(cultureName, out var content) &&
                !string.IsNullOrWhiteSpace(content))
            {
                return content;
            }
        }

        return localizedContents.Values.FirstOrDefault(content => !string.IsNullOrWhiteSpace(content)) ??
               localizedContents.Values.First();
    }

    protected virtual int GetPrimaryCultureOrder(string cultureName)
    {
        var index = Array.FindIndex(
            PrimaryCultureNames,
            primaryCultureName => primaryCultureName.Equals(cultureName, StringComparison.OrdinalIgnoreCase));

        return index >= 0 ? index : PrimaryCultureNames.Length;
    }

    protected virtual string GetCultureName(TemplateDefinition definition, string fileName, int fileCount)
    {
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);

        if ((fileCount > 1 || IsCultureName(fileNameWithoutExtension)) &&
            !string.IsNullOrWhiteSpace(fileNameWithoutExtension))
        {
            return fileNameWithoutExtension;
        }

        return definition.DefaultCultureName ?? "en";
    }

    protected virtual MessageChannel InferMessageChannel(TemplateDefinition definition)
    {
        var templateIdentity = $"{definition.Name} {definition.GetVirtualFilePathOrNull()}".ToLowerInvariant();

        if (templateIdentity.Contains("sms"))
        {
            return MessageChannel.SMS;
        }

        if (templateIdentity.Contains("voice"))
        {
            return MessageChannel.Voice;
        }

        if (templateIdentity.Contains("telegram"))
        {
            return MessageChannel.Telegram;
        }

        if (templateIdentity.Contains("push"))
        {
            return MessageChannel.Push;
        }

        return MessageChannel.Email;
    }

    protected virtual string GetStaticTemplateDescription(TemplateDefinition definition, string culture)
    {
        using (CultureHelper.Use(culture))
        {
            var descriptionKey = $"TextTemplate:{definition.Name}:Description";
            var localized = _localizer[descriptionKey].Value;

            if (!string.IsNullOrWhiteSpace(localized) && !string.Equals(localized, descriptionKey, StringComparison.Ordinal))
            {
                return localized;
            }

            var displayName = MessageTemplateLocalizationHelper.ResolveDisplayName(_localizer, definition.Name);
            return $"Defines the channel-ready content, variables, and business wording for {displayName}.";
        }
    }

    protected virtual async Task UpdateStaticSystemTemplateDescriptionAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        string description)
    {
        var template = await _templateRepository.FindByKeyAsync(templateKey, culture, tenantId);

        if (template == null || !template.IsSystem || string.Equals(template.Description, description, StringComparison.Ordinal))
        {
            return;
        }

        template.SetDescription(description);
        await _templateRepository.UpdateAsync(template);
    }

    protected virtual async Task RefreshStaticSystemTemplateAsync(
        string templateKey,
        string culture,
        string content,
        Guid? tenantId,
        string description)
    {
        var template = await _templateRepository.FindByKeyAsync(templateKey, culture, tenantId);
        if (template == null || !template.IsSystem)
        {
            return;
        }

        var changed = false;

        if (!string.Equals(template.Content, content, StringComparison.Ordinal))
        {
            template.SetContent(content);
            changed = true;
        }

        if (!string.Equals(template.Description, description, StringComparison.Ordinal))
        {
            template.SetDescription(description);
            changed = true;
        }

        if (!changed)
        {
            return;
        }

        await _templateRepository.UpdateAsync(template);
        _logger.LogInformation(
            "Refreshed static system template: {TemplateKey} ({Culture})",
            templateKey,
            culture);
    }

    /// <summary>
    /// Refreshes default (isSystem) provider-defined templates when localized content or variables change in code.
    /// Customized (non-system) templates are left untouched.
    /// </summary>
    protected virtual async Task RefreshSystemTemplateFromDefinitionAsync(
        MessageTemplateDefinition definition,
        string culture,
        string content,
        Guid? tenantId)
    {
        var template = await _templateRepository.FindByKeyAsync(definition.Key, culture, tenantId);
        if (template == null || !template.IsSystem)
        {
            return;
        }

        var changed = false;

        if (!string.Equals(template.Content, content, StringComparison.Ordinal))
        {
            template.SetContent(content);
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(definition.Description) &&
            !string.Equals(template.Description, definition.Description, StringComparison.Ordinal))
        {
            template.SetDescription(definition.Description);
            changed = true;
        }

        if (definition.Variables is { Count: > 0 })
        {
            var variables = definition.Variables.Select(v => new MessageTemplateVariable(
                v.Key,
                v.Description,
                v.IsRequired,
                v.DefaultValue,
                v.SampleValue)).ToList();

            var currentVariablesJson = template.VariablesJson ?? string.Empty;
            var nextVariablesJson = System.Text.Json.JsonSerializer.Serialize(variables);
            if (!string.Equals(currentVariablesJson, nextVariablesJson, StringComparison.Ordinal))
            {
                template.SetVariables(variables);
                changed = true;
            }
        }

        if (!changed)
        {
            return;
        }

        await _templateRepository.UpdateAsync(template);
        _logger.LogInformation(
            "Refreshed system template content: {TemplateKey} ({Culture})",
            definition.Key,
            culture);
    }

    protected virtual bool IsCultureName(string cultureName)
    {
        try
        {
            CultureInfo.GetCultureInfo(cultureName);
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }
    
    /// <summary>
    /// Discovers all concrete classes that inherit from MessageTemplateDefinitionProvider
    /// Scans all loaded assemblies in the current AppDomain
    /// Similar to how ABP discovers PermissionDefinitionProvider and SettingDefinitionProvider
    /// </summary>
    private List<Type> DiscoverTemplateProviders()
    {
        var providerBaseType = typeof(MessageTemplateDefinitionProvider);
        var discoveredProviders = new List<Type>();
        
        try
        {
            // Get all loaded assemblies
            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !a.ReflectionOnly)
                .ToList();
            
            _logger.LogDebug("Scanning {AssemblyCount} assemblies for template providers", assemblies.Count);
            
            foreach (var assembly in assemblies)
            {
                try
                {
                    // Find all concrete classes that inherit from MessageTemplateDefinitionProvider
                    var types = assembly.GetTypes()
                        .Where(t => 
                            t.IsClass && 
                            !t.IsAbstract && 
                            providerBaseType.IsAssignableFrom(t) &&
                            t != providerBaseType)
                        .ToList();
                    
                    if (types.Any())
                    {
                        _logger.LogDebug("Found {Count} provider(s) in assembly {AssemblyName}", 
                            types.Count, assembly.GetName().Name);
                        discoveredProviders.AddRange(types);
                    }
                }
                catch (ReflectionTypeLoadException ex)
                {
                    // Log but continue - some assemblies might fail to load types
                    _logger.LogDebug(ex, "Failed to load types from assembly {AssemblyName}", assembly.GetName().Name);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error scanning assembly {AssemblyName} for template providers", assembly.GetName().Name);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to discover template providers");
        }
        
        return discoveredProviders;
    }
}
