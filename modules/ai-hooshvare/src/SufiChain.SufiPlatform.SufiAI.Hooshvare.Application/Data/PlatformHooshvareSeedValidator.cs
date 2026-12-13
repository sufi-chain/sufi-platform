using System.Text.RegularExpressions;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class PlatformHooshvareSeedValidator : IPlatformHooshvareSeedValidator
{
    protected IMCPToolRegistry McpToolRegistry { get; }
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IHooshvareContextFieldRegistry ContextFieldRegistry { get; }

    public PlatformHooshvareSeedValidator(
        IMCPToolRegistry mcpToolRegistry,
        ILocalizationTextSeeder localizationTextSeeder,
        ICurrentTenant currentTenant,
        IHooshvareContextFieldRegistry contextFieldRegistry)
    {
        McpToolRegistry = mcpToolRegistry;
        LocalizationTextSeeder = localizationTextSeeder;
        CurrentTenant = currentTenant;
        ContextFieldRegistry = contextFieldRegistry;
    }

    public virtual async Task ValidateAsync(
        PlatformHooshvareSeedDefinition definition,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(definition);

        ValidateRequiredText(definition.Key, nameof(definition.Key), HooshvareConsts.MaxKeyLength);
        ValidateRequiredText(
            definition.SourceModule,
            nameof(definition.SourceModule),
            HooshvareConsts.MaxSourceModuleLength);
        ValidateRequiredText(definition.Purpose, nameof(definition.Purpose), HooshvareConsts.MaxPurposeLength);
        ValidateRequiredText(
            definition.DisplayName,
            nameof(definition.DisplayName),
            HooshvareConsts.MaxDisplayNameLength);
        ValidateRequiredText(
            definition.SystemPrompt,
            nameof(definition.SystemPrompt),
            HooshvareConsts.MaxSystemPromptLength);

        if (definition.EntityVersion < 0)
        {
            throw new ArgumentException("EntityVersion cannot be negative.", nameof(definition));
        }

        var runtimeOptions = definition.RuntimeOptions
            ?? throw new ArgumentException("RuntimeOptions is required.", nameof(definition));

        if (runtimeOptions.RagTopK is <= 0)
        {
            throw new ArgumentException("RagTopK must be positive when specified.", nameof(definition));
        }

        if (runtimeOptions.RagMinSimilarity is { } ragMinSimilarity
            && (float.IsNaN(ragMinSimilarity) || ragMinSimilarity is < 0f or > 1f))
        {
            throw new ArgumentException("RagMinSimilarity must be between 0 and 1.", nameof(definition));
        }

        if (runtimeOptions.RagArticleExpandMinSimilarity is { } expandMin
            && (float.IsNaN(expandMin) || expandMin is < 0f or > 1f))
        {
            throw new ArgumentException("RagArticleExpandMinSimilarity must be between 0 and 1.", nameof(definition));
        }

        if (runtimeOptions.RagArticleExpandMaxResults is <= 0)
        {
            throw new ArgumentException("RagArticleExpandMaxResults must be positive when specified.", nameof(definition));
        }

        if (runtimeOptions.Temperature is { } temperature
            && (float.IsNaN(temperature) || float.IsInfinity(temperature) || temperature < 0 || temperature > 2))
        {
            throw new ArgumentException("Temperature must be between 0 and 2.", nameof(definition));
        }

        if (definition.RequiredContextKeys.Any(string.IsNullOrWhiteSpace)
            || definition.RequiredContextKeys
                .Select(key => key.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != definition.RequiredContextKeys.Count)
        {
            throw new ArgumentException(
                "Required context keys must be non-empty and unique.",
                nameof(definition));
        }

        ValidateRegisteredContextKeys(definition);

        var allowedToolNames = runtimeOptions.AllowedMcpToolNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (runtimeOptions.UseMcpTools && allowedToolNames.Count == 0)
        {
            throw new ArgumentException(
                "MCP-enabled hooshvares require a non-empty tool allowlist.",
                nameof(definition));
        }

        if (!runtimeOptions.UseMcpTools && allowedToolNames.Count > 0)
        {
            throw new ArgumentException(
                "MCP tool names cannot be configured when MCP is disabled.",
                nameof(definition));
        }

        if (allowedToolNames.Count > 0)
        {
            // sufi-chain#746: Console MCP rows are operator-configured, so a well-formed
            // external.<server>.<tool> name cannot resolve at seed time. #557 owns the connection.
            // Malformed external names still fail. Internal names still have to resolve.
            var internalNames = new List<string>();
            foreach (var name in allowedToolNames)
            {
                if (IsWellFormedExternalToolName(name))
                {
                    continue;
                }

                if (name.StartsWith("external.", StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        $"Hooshvare seed contains a malformed external MCP tool name: {name}.",
                        nameof(definition));
                }

                internalNames.Add(name);
            }

            if (internalNames.Count > 0)
            {
                var resolution = await McpToolRegistry.ResolveAsync(internalNames, cancellationToken);
                if (resolution.Diagnostics.Count > 0 || resolution.Tools.Count != internalNames.Count)
                {
                    var unresolved = resolution.Diagnostics
                        .Select(item => item.ToolName)
                        .Concat(internalNames.Except(
                            resolution.Tools.Select(tool => tool.Name),
                            StringComparer.Ordinal))
                        .Distinct(StringComparer.Ordinal);
                    throw new ArgumentException(
                        $"Hooshvare seed contains unresolved MCP tools: {string.Join(", ", unresolved)}.",
                        nameof(definition));
                }
            }
        }

        await ValidateShortcutsAsync(definition, cancellationToken);
        await ValidateBusinessLocalizationsAsync(definition, cancellationToken);
        ValidatePublicSafety(definition);
    }

    protected virtual async Task ValidateShortcutsAsync(
        PlatformHooshvareSeedDefinition definition,
        CancellationToken cancellationToken)
    {
        var shortcutPromptsJson = definition.ShortcutPromptsJson;
        if (string.IsNullOrWhiteSpace(shortcutPromptsJson))
        {
            if (definition.ShortcutCapabilities.Count > 0)
            {
                throw new ArgumentException(
                    "Shortcut capability requirements cannot be configured without shortcut prompts.",
                    nameof(definition));
            }
            return;
        }

        if (shortcutPromptsJson.Length > HooshvareConsts.MaxShortcutPromptsJsonLength)
        {
            throw new ArgumentException("Shortcut prompts exceed the supported length.", nameof(shortcutPromptsJson));
        }

        var document = HooshvareShortcutPromptsDocument.TryParse(shortcutPromptsJson);
        if (document == null)
        {
            throw new ArgumentException("Shortcut prompts JSON is invalid.", nameof(shortcutPromptsJson));
        }

        if (document.Version >= HooshvareShortcutPromptsDocument.CurrentVersion
            && (string.IsNullOrWhiteSpace(document.ResourceName)
                || document.Keys.Count == 0
                || document.Keys.Any(string.IsNullOrWhiteSpace)))
        {
            throw new ArgumentException(
                "Localized shortcut documents require a resource name and non-empty keys.",
                nameof(shortcutPromptsJson));
        }

        if (document.Version >= HooshvareShortcutPromptsDocument.CurrentVersion)
        {
            var shortcutKeys = document.Keys.ToHashSet(StringComparer.Ordinal);
            var capabilityKeys = definition.ShortcutCapabilities.Keys.ToHashSet(StringComparer.Ordinal);
            if (!shortcutKeys.SetEquals(capabilityKeys))
            {
                throw new ArgumentException(
                    "Every localized shortcut must declare exactly one capability requirement.",
                    nameof(definition));
            }

            if (definition.ShortcutCapabilities.Values.Contains(HooshvareShortcutCapability.Mcp)
                && !definition.RuntimeOptions.UseMcpTools)
            {
                throw new ArgumentException("An MCP shortcut requires MCP runtime access.", nameof(definition));
            }

            if (definition.ShortcutCapabilities.Values.Contains(HooshvareShortcutCapability.Rag)
                && !definition.RuntimeOptions.UseRag)
            {
                throw new ArgumentException("A RAG shortcut requires RAG runtime access.", nameof(definition));
            }

            if (definition.ShortcutCapabilities.Values.Contains(HooshvareShortcutCapability.Context)
                && definition.RequiredContextKeys.Count == 0
                && ContextFieldRegistry.GetFields(definition.Key).Count == 0)
            {
                throw new ArgumentException(
                    "A context-backed shortcut requires at least one canonical context key.",
                    nameof(definition));
            }

            await ValidateShortcutLocalizationsAsync(document, cancellationToken);
        }
    }

    protected virtual async Task ValidateShortcutLocalizationsAsync(
        HooshvareShortcutPromptsDocument document,
        CancellationToken cancellationToken)
    {
        // Prefer LocalizationText (ambient UoW) over IStringLocalizer/cache so seed-time
        // inserts are visible before the data seeder unit of work commits.
        foreach (var culture in HooshvareLocalizedShortcutPromptsBuilder.SupportedCultures)
        {
            foreach (var key in document.Keys)
            {
                var value = await LocalizationTextSeeder.FindValueAsync(
                    document.ResourceName!,
                    culture,
                    key,
                    CurrentTenant.Id,
                    cancellationToken: cancellationToken);
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException(
                        $"Shortcut localization '{key}' is missing for culture '{culture}'.",
                        nameof(document));
                }
            }
        }
    }

    protected virtual void ValidateRegisteredContextKeys(PlatformHooshvareSeedDefinition definition)
    {
        if (!ContextFieldRegistry.IsRegistered(definition.Key))
        {
            return;
        }

        var fields = ContextFieldRegistry.GetFields(definition.Key);
        var catalogKeys = fields
            .Select(field => field.Key)
            .ToList();
        if (catalogKeys.Count != catalogKeys.Distinct(StringComparer.OrdinalIgnoreCase).Count())
        {
            throw new ArgumentException(
                $"Context field catalog for '{definition.Key}' contains duplicate keys.",
                nameof(definition));
        }

        var requiredCatalogKeys = fields
            .Where(field => field.Required)
            .Select(field => field.Key)
            .ToHashSet(StringComparer.Ordinal);
        var seedKeys = definition.RequiredContextKeys
            .Select(key => key.Trim())
            .ToHashSet(StringComparer.Ordinal);

        if (!requiredCatalogKeys.SetEquals(seedKeys))
        {
            throw new ArgumentException(
                $"Required context keys for '{definition.Key}' must match the registered catalog.",
                nameof(definition));
        }
    }

    protected virtual void ValidatePublicSafety(PlatformHooshvareSeedDefinition definition)
    {
        if (!definition.IsPublic)
        {
            return;
        }

        if (!definition.HasPublicSafetyPolicy)
        {
            throw new ArgumentException(
                "Public hooshvares require an explicit public safety policy.",
                nameof(definition));
        }
    }

    protected virtual async Task ValidateBusinessLocalizationsAsync(
        PlatformHooshvareSeedDefinition definition,
        CancellationToken cancellationToken)
    {
        var resourceName = definition.LocalizationResourceName;
        if (string.IsNullOrWhiteSpace(resourceName))
        {
            if (HooshvareBusinessLocalizationService.IsBusinessLocalizationKey(definition.DisplayName)
                || HooshvareBusinessLocalizationService.IsBusinessLocalizationKey(definition.SystemPrompt))
            {
                throw new ArgumentException(
                    "Business localization keys require a localization resource name.",
                    nameof(definition));
            }

            return;
        }

        foreach (var culture in HooshvareLocalizedShortcutPromptsBuilder.SupportedCultures)
        {
            await ValidateLocalizedValueAsync(
                resourceName,
                definition.DisplayName,
                culture,
                cancellationToken);
            await ValidateLocalizedValueAsync(
                resourceName,
                definition.SystemPrompt,
                culture,
                cancellationToken);
        }
    }

    private async Task ValidateLocalizedValueAsync(
        string resourceName,
        string storedKeyOrText,
        string culture,
        CancellationToken cancellationToken)
    {
        if (!HooshvareBusinessLocalizationService.IsBusinessLocalizationKey(storedKeyOrText))
        {
            return;
        }

        var value = await LocalizationTextSeeder.FindValueAsync(
            resourceName,
            culture,
            storedKeyOrText,
            CurrentTenant.Id,
            cancellationToken: cancellationToken);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"Hooshvare localization '{storedKeyOrText}' is missing for culture '{culture}'.",
                nameof(storedKeyOrText));
        }
    }

    private static bool IsWellFormedExternalToolName(string name)
    {
        const string prefix = "external.";
        if (!name.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var rest = name[prefix.Length..];
        var separator = rest.IndexOf('.');
        if (separator <= 0 || separator >= rest.Length - 1)
        {
            return false;
        }

        var server = rest[..separator];
        var tool = rest[(separator + 1)..];
        return ExternalServerKey.IsMatch(server) && ExternalToolName.IsMatch(tool);
    }

    private static readonly Regex ExternalServerKey = new(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex ExternalToolName = new(
        "^[A-Za-z0-9_-]+$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static void ValidateRequiredText(string value, string propertyName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
        {
            throw new ArgumentException(
                $"{propertyName} is required and must not exceed {maxLength} characters.",
                propertyName);
        }
    }
}
