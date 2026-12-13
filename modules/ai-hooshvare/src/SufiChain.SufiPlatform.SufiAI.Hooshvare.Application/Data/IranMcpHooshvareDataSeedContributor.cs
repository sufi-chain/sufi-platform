using System.Text.Json;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Host Iran MCP assistants. Legacy category/job rows stay seeded but retired (disabled, private).
/// Six public active Smart Assistant groups replace them for Inbox discovery.
/// </summary>
public class IranMcpHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    public const string EmbeddedResourceName = "SufiChain.SufiPlatform.SufiAI.Hooshvare.Data.iran-mcp-hooshvares.json";

    public const string JobEmbeddedResourceName = "SufiChain.SufiPlatform.SufiAI.Hooshvare.Data.iran-mcp-job-hooshvares.json";

    public const string GroupEmbeddedResourceName = "SufiChain.SufiPlatform.SufiAI.Hooshvare.Data.iran-mcp-group-hooshvares.json";

    public const int MaxAllowedToolsPerGroup = 256;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    protected IPlatformHooshvareDefinitionSeeder Seeder { get; }
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder { get; }
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }
    protected IHooshvareDefinitionRepository DefinitionRepository { get; }

    public IranMcpHooshvareDataSeedContributor(
        IPlatformHooshvareDefinitionSeeder seeder,
        HooshvareLocalizedShortcutPromptsBuilder shortcutPromptsBuilder,
        ILocalizationTextSeeder localizationTextSeeder,
        IHooshvareDefinitionRepository definitionRepository)
    {
        Seeder = seeder;
        ShortcutPromptsBuilder = shortcutPromptsBuilder;
        LocalizationTextSeeder = localizationTextSeeder;
        DefinitionRepository = definitionRepository;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        return LoadDocuments().SelectMany(document =>
        {
            if (document.Publish)
            {
                throw new InvalidOperationException("Iran MCP hooshvares are not published as a catalog batch.");
            }

            return document.Definitions.Select(item => CreateSnapshot(document, item));
        }).ToList();
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId.HasValue)
        {
            return;
        }

        foreach (var snapshot in GetSnapshots())
        {
            await PlatformHooshvareLocalizationSeeder.SeedAsync(
                LocalizationTextSeeder,
                snapshot.Definition.LocalizationResourceName!,
                snapshot.Key,
                snapshot.Texts!,
                context.TenantId);
            await Seeder.SeedAsync(snapshot.Definition, context);
        }

        await RetireLegacyDefinitionsAsync();
    }

    protected virtual async Task RetireLegacyDefinitionsAsync()
    {
        var retireKeys = Load(GroupEmbeddedResourceName).Definitions
            .SelectMany(entry => entry.RetiresKeys ?? [])
            .Distinct(StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);

        if (retireKeys.Count == 0)
        {
            return;
        }

        foreach (var key in retireKeys)
        {
            var definition = await DefinitionRepository.FindByKeyAsync(key, tenantId: null);
            if (definition == null)
            {
                continue;
            }

            var changed = false;
            if (definition.IsEnabled)
            {
                definition.Disable();
                changed = true;
            }

            if (definition.IsPublic)
            {
                definition.SetVisibility(false);
                changed = true;
            }

            if (changed)
            {
                await DefinitionRepository.UpdateAsync(definition, autoSave: true);
            }
        }
    }

    protected virtual PlatformHooshvareSeedSnapshot CreateSnapshot(
        IranMcpHooshvareFile document,
        IranMcpHooshvareEntry entry)
    {
        var isGroup = IranMcpJobHooshvareAccess.IsGroupKey(entry.Key);
        if (isGroup)
        {
            if (!entry.DefaultEnabled || !entry.IsPublic || !entry.HostOnly)
            {
                throw new InvalidOperationException(
                    $"Iran MCP group hooshvare '{entry.Key}' must be host-only, enabled, and public.");
            }
        }
        else if (entry.DefaultEnabled || entry.IsPublic || !entry.HostOnly)
        {
            throw new InvalidOperationException(
                $"Legacy Iran MCP hooshvare '{entry.Key}' must stay host-only, disabled, and private.");
        }

        var requiredFeature = string.IsNullOrWhiteSpace(entry.RequiredFeatureName)
            ? null
            : entry.RequiredFeatureName.Trim();
        if (isGroup || IranMcpJobHooshvareAccess.IsJobKey(entry.Key))
        {
            if (requiredFeature != SufiAiHooshvaresFeatures.IranMcp)
            {
                throw new InvalidOperationException(
                    $"Iran MCP hooshvare '{entry.Key}' requires feature '{SufiAiHooshvaresFeatures.IranMcp}'.");
            }
        }
        else if (requiredFeature != null)
        {
            throw new InvalidOperationException($"Iran MCP category hooshvare '{entry.Key}' does not take a feature gate.");
        }

        var toolCap = isGroup ? MaxAllowedToolsPerGroup : 24;
        if (entry.AllowedMcpToolNames.Count == 0 || entry.AllowedMcpToolNames.Count > toolCap)
        {
            throw new InvalidOperationException($"Iran MCP hooshvare '{entry.Key}' is outside the tool cap ({toolCap}).");
        }

        var texts = new HooshvareSeedTexts
        {
            DisplayName = RequireCultures(entry.Key, entry.DisplayName),
            SystemPrompt = RequireCultures(entry.Key, entry.SystemPrompt),
            Shortcuts = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal)
            {
                [entry.Shortcut.Id] = RequireCultures(entry.Key, new Dictionary<string, string>
                {
                    ["en"] = entry.Shortcut.En,
                    ["fa"] = entry.Shortcut.Fa,
                    ["ar"] = entry.Shortcut.Ar,
                    ["es"] = entry.Shortcut.Es
                })
            }
        };
        var shortcutKey = BusinessLocalizationKeys.HooshvareShortcut(entry.Key, entry.Shortcut.Id);
        return new PlatformHooshvareSeedSnapshot
        {
            Key = entry.Key,
            Texts = texts,
            Definition = new PlatformHooshvareSeedDefinition
            {
                Key = entry.Key,
                SourceModule = document.SourceModule,
                LocalizationResourceName = document.LocalizationResourceName,
                DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(entry.Key),
                Kind = HooshvareKind.Assistant,
                Purpose = entry.Purpose,
                RequiredFeatureName = requiredFeature,
                DefaultEnabled = isGroup,
                PersistChatSession = false,
                IsPublic = isGroup,
                HasPublicSafetyPolicy = isGroup,
                EntityVersion = document.EntityVersion,
                SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(entry.Key),
                RuntimeOptions = new HooshvareRuntimeOptions
                {
                    UseMcpTools = true,
                    UseRag = false,
                    AllowedMcpToolNames = entry.AllowedMcpToolNames.ToList()
                },
                ShortcutPromptsJson = ShortcutPromptsBuilder.BuildKeysJson(
                    document.LocalizationResourceName,
                    [shortcutKey],
                    defaultCulture: "fa"),
                ShortcutCapabilities = new Dictionary<string, HooshvareShortcutCapability>(StringComparer.Ordinal)
                {
                    [shortcutKey] = HooshvareShortcutCapability.Mcp
                }
            }
        };
    }

    private static IReadOnlyDictionary<string, string> RequireCultures(string key, IReadOnlyDictionary<string, string> values)
    {
        foreach (var culture in HooshvareLocalizedShortcutPromptsBuilder.SupportedCultures)
        {
            if (!values.TryGetValue(culture, out var text) || string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException($"Iran MCP hooshvare '{key}' is missing culture '{culture}'.");
            }
        }

        return values;
    }

    private static IReadOnlyList<IranMcpHooshvareFile> LoadDocuments()
    {
        return [Load(EmbeddedResourceName), Load(JobEmbeddedResourceName), Load(GroupEmbeddedResourceName)];
    }

    private static IranMcpHooshvareFile Load(string resourceName)
    {
        using var stream = typeof(IranMcpHooshvareDataSeedContributor).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' was not found.");
        return JsonSerializer.Deserialize<IranMcpHooshvareFile>(stream, JsonOptions)
            ?? throw new InvalidOperationException("Iran MCP hooshvare catalog is empty.");
    }

    public sealed class IranMcpHooshvareFile
    {
        public string SourceModule { get; set; } = "SufiAI.Hooshvare";

        public string LocalizationResourceName { get; set; } = "AI";

        public int EntityVersion { get; set; } = 1;

        public bool Publish { get; set; }

        public List<IranMcpHooshvareEntry> Definitions { get; set; } = [];
    }

    public sealed class IranMcpHooshvareEntry
    {
        public string Key { get; set; } = string.Empty;

        public string Purpose { get; set; } = string.Empty;

        public bool DefaultEnabled { get; set; }

        public bool IsPublic { get; set; }

        public bool HostOnly { get; set; }

        public string? RequiredFeatureName { get; set; }

        public Dictionary<string, string> DisplayName { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, string> SystemPrompt { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public IranMcpShortcut Shortcut { get; set; } = new();

        public List<string> AllowedMcpToolNames { get; set; } = [];

        public List<string>? RetiresKeys { get; set; }
    }

    public sealed class IranMcpShortcut
    {
        public string Id { get; set; } = "Lookup";

        public string En { get; set; } = string.Empty;

        public string Fa { get; set; } = string.Empty;

        public string Ar { get; set; } = string.Empty;

        public string Es { get; set; } = string.Empty;
    }
}
