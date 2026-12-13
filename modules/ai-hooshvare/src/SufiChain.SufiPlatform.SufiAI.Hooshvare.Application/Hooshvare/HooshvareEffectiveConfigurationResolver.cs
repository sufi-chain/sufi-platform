using System.Security.Cryptography;

using System.Text;

using System.Text.Json;

using Volo.Abp;

using Volo.Abp.DependencyInjection;

using Volo.Abp.MultiTenancy;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class HooshvareEffectiveConfigurationResolver : ITransientDependency

{

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);



    protected IHooshvareDefinitionOverrideRepository OverrideRepository { get; }

    protected IHooshvareRagProjectBindingRepository RagProjectBindingRepository { get; }

    protected IHooshvareWorkspaceResolver WorkspaceResolver { get; }

    protected IHooshvareRagProjectBindingListCache? BindingCache { get; }

    protected ICurrentTenant? CurrentTenant { get; }



    public HooshvareEffectiveConfigurationResolver(

        IHooshvareDefinitionOverrideRepository overrideRepository,

        IHooshvareRagProjectBindingRepository ragProjectBindingRepository,

        IHooshvareWorkspaceResolver workspaceResolver,

        IHooshvareRagProjectBindingListCache? bindingCache = null,

        ICurrentTenant? currentTenant = null)

    {

        OverrideRepository = overrideRepository;

        RagProjectBindingRepository = ragProjectBindingRepository;

        WorkspaceResolver = workspaceResolver;

        BindingCache = bindingCache;

        CurrentTenant = currentTenant;

    }



    public virtual async Task<HooshvareEffectiveConfigurationDto> ResolveAsync(

        HooshvareDefinition definition,

        CancellationToken cancellationToken = default)

    {

        var configuration = FromDefinition(definition);

        var definitionOverride = await OverrideRepository.FindByHooshvareAsync(definition.Id, cancellationToken);

        var isSeedStale = false;

        if (definitionOverride != null)

        {

            var fromDefinition = FromDefinition(definition);

            configuration = Deserialize(definitionOverride.ConfigurationJson);

            MergeLegacyRagFields(configuration, fromDefinition);

            var currentSeedFingerprint = Fingerprint(fromDefinition);

            isSeedStale = definition.IsStatic

                && definitionOverride.IsSeedStale(definition.EntityVersion, currentSeedFingerprint);

        }

        configuration.RagSourceName = HooshvareRagSourceNames.Normalize(configuration.RagSourceName);

        configuration.RagProjectIds = HooshvareRagSourceNames.IsHooshvareKnowledgeBase(configuration.RagSourceName)

            ? new List<Guid>()

            : await LoadEnabledProjectIdsAsync(definition.Id, cancellationToken);



        var workspaceBinding = await WorkspaceResolver.ResolveAsync(configuration.WorkspaceId, cancellationToken);

        if (!workspaceBinding.IsActive)

        {

            throw new BusinessException(AIHooshvareErrorCodes.WorkspaceNotFound)

                .WithData("WorkspaceId", configuration.WorkspaceId);

        }



        return new HooshvareEffectiveConfigurationDto

        {

            SystemPrompt = configuration.SystemPrompt,

            WorkspaceId = configuration.WorkspaceId,

            WorkspaceName = workspaceBinding.WorkspaceName,

            Temperature = configuration.Temperature,

            UseMcpTools = configuration.UseMcpTools,

            AllowedMcpToolNames = configuration.AllowedMcpToolNames.ToList(),

            UseRag = configuration.UseRag,
            UseWebSearch = configuration.UseWebSearch,
            WebSearchMaxResults = configuration.WebSearchMaxResults,
            WebSearchMaxPagesToFetch = configuration.WebSearchMaxPagesToFetch,

            RagTopK = configuration.RagTopK,

            RagMinSimilarity = configuration.RagMinSimilarity,

            RagArticleExpandMinSimilarity = configuration.RagArticleExpandMinSimilarity,

            RagArticleExpandMaxResults = configuration.RagArticleExpandMaxResults,

            RagSourceName = configuration.RagSourceName,

            RagFilterByProjectId = configuration.RagFilterByProjectId,

            RagMetadataFilters = HooshvareRagRuntimeOptionsDefaults.NormalizeMetadataFilters(configuration.RagMetadataFilters),

            RagProjectIds = configuration.RagProjectIds.ToList(),

            AllowComposerEmoji = configuration.AllowComposerEmoji,

            AllowComposerAudio = configuration.AllowComposerAudio,

            AllowComposerAttachment = configuration.AllowComposerAttachment,

            AllowComposerContext = configuration.AllowComposerContext,

            Fingerprint = Fingerprint(configuration),

            PromptVersion = definition.PromptVersion,

            EntityVersion = definition.EntityVersion,

            HasActiveOverride = definitionOverride != null,

            IsSeedStale = isSeedStale

        };

    }



    protected virtual async Task<List<Guid>> LoadEnabledProjectIdsAsync(

        Guid hooshvareId,

        CancellationToken cancellationToken)

    {

        var sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase;

        var tenantId = CurrentTenant?.Id;

        if (BindingCache != null

            && BindingCache.TryGetEnabledProjectIds(tenantId, hooshvareId, sourceName, out var cached))

        {

            return cached.ToList();

        }



        var projectIds = (await RagProjectBindingRepository.GetListByHooshvareAsync(

                hooshvareId,

                sourceName,

                cancellationToken: cancellationToken))

            .Where(binding => binding.IsEnabled)

            .Select(binding => binding.ProjectId)

            .Distinct()

            .OrderBy(projectId => projectId)

            .ToList();

        BindingCache?.SetEnabledProjectIds(tenantId, hooshvareId, sourceName, projectIds);

        return projectIds;

    }



    public virtual HooshvareEditableConfigurationDto FromDefinition(HooshvareDefinition definition)

    {

        return new HooshvareEditableConfigurationDto

        {

            SystemPrompt = definition.SystemPrompt,

            WorkspaceId = definition.WorkspaceId,

            Temperature = definition.RuntimeOptions.Temperature,

            UseMcpTools = definition.RuntimeOptions.UseMcpTools,

            AllowedMcpToolNames = definition.RuntimeOptions.AllowedMcpToolNames.ToList(),

            UseRag = definition.RuntimeOptions.UseRag,
            UseWebSearch = definition.RuntimeOptions.UseWebSearch,
            WebSearchMaxResults = definition.RuntimeOptions.WebSearchMaxResults,
            WebSearchMaxPagesToFetch = definition.RuntimeOptions.WebSearchMaxPagesToFetch,

            RagTopK = definition.RuntimeOptions.RagTopK,

            RagMinSimilarity = definition.RuntimeOptions.RagMinSimilarity,

            RagArticleExpandMinSimilarity = definition.RuntimeOptions.RagArticleExpandMinSimilarity,

            RagArticleExpandMaxResults = definition.RuntimeOptions.RagArticleExpandMaxResults,

            RagSourceName = definition.RuntimeOptions.RagSourceName,

            RagFilterByProjectId = definition.RuntimeOptions.RagFilterByProjectId,

            RagMetadataFilters = HooshvareRagRuntimeOptionsDefaults.NormalizeMetadataFilters(

                definition.RuntimeOptions.RagMetadataFilters),

            AllowComposerEmoji = definition.RuntimeOptions.AllowComposerEmoji,

            AllowComposerAudio = definition.RuntimeOptions.AllowComposerAudio,

            AllowComposerAttachment = definition.RuntimeOptions.AllowComposerAttachment,

            AllowComposerContext = definition.RuntimeOptions.AllowComposerContext,

            RagProjectIds = new()

        };

    }



    public virtual string Serialize(HooshvareEditableConfigurationDto configuration)

    {

        return JsonSerializer.Serialize(Normalize(configuration), JsonOptions);

    }



    public virtual HooshvareEditableConfigurationDto Deserialize(string json)

    {

        return Normalize(

            JsonSerializer.Deserialize<HooshvareEditableConfigurationDto>(json, JsonOptions)

            ?? throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration));

    }



    public virtual string Fingerprint(HooshvareEditableConfigurationDto configuration)

    {

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Serialize(configuration))));

    }



    public virtual HooshvareEditableConfigurationDto Normalize(HooshvareEditableConfigurationDto configuration)

    {

        return new HooshvareEditableConfigurationDto

        {

            SystemPrompt = configuration.SystemPrompt?.Trim() ?? string.Empty,

            WorkspaceId = configuration.WorkspaceId,

            Temperature = configuration.Temperature,

            UseMcpTools = configuration.UseMcpTools,

            AllowedMcpToolNames = (configuration.AllowedMcpToolNames ?? new List<string>())

                .Where(name => !string.IsNullOrWhiteSpace(name))

                .Select(name => name.Trim())

                .Distinct(StringComparer.Ordinal)

                .OrderBy(name => name, StringComparer.Ordinal)

                .ToList(),

            UseRag = configuration.UseRag,
            UseWebSearch = configuration.UseWebSearch,
            WebSearchMaxResults = configuration.WebSearchMaxResults,
            WebSearchMaxPagesToFetch = configuration.WebSearchMaxPagesToFetch,

            RagTopK = configuration.RagTopK,

            RagMinSimilarity = configuration.RagMinSimilarity,

            RagArticleExpandMinSimilarity = configuration.RagArticleExpandMinSimilarity,

            RagArticleExpandMaxResults = configuration.RagArticleExpandMaxResults,

            RagSourceName = HooshvareRagSourceNames.Normalize(configuration.RagSourceName),

            RagFilterByProjectId = configuration.RagFilterByProjectId,

            RagMetadataFilters = HooshvareRagRuntimeOptionsDefaults.NormalizeMetadataFilters(

                configuration.RagMetadataFilters),

            AllowComposerEmoji = configuration.AllowComposerEmoji,

            AllowComposerAudio = configuration.AllowComposerAudio,

            AllowComposerAttachment = configuration.AllowComposerAttachment,

            AllowComposerContext = configuration.AllowComposerContext,

            RagProjectIds = (configuration.RagProjectIds ?? new List<Guid>())

                .Where(id => id != Guid.Empty)

                .Distinct()

                .OrderBy(id => id)

                .ToList()

        };

    }



    private static void MergeLegacyRagFields(

        HooshvareEditableConfigurationDto configuration,

        HooshvareEditableConfigurationDto fromDefinition)

    {

        if (string.IsNullOrWhiteSpace(configuration.RagSourceName))

        {

            configuration.RagSourceName = fromDefinition.RagSourceName;

            if (!configuration.RagFilterByProjectId)

            {

                configuration.RagFilterByProjectId = fromDefinition.RagFilterByProjectId;

            }

        }



        configuration.RagMinSimilarity ??= fromDefinition.RagMinSimilarity;

        configuration.RagArticleExpandMinSimilarity ??= fromDefinition.RagArticleExpandMinSimilarity;

        configuration.RagArticleExpandMaxResults ??= fromDefinition.RagArticleExpandMaxResults;

        if (configuration.RagMetadataFilters.Count == 0 && fromDefinition.RagMetadataFilters.Count > 0)

        {

            configuration.RagMetadataFilters = HooshvareRagRuntimeOptionsDefaults.NormalizeMetadataFilters(

                fromDefinition.RagMetadataFilters);

        }

    }

}

