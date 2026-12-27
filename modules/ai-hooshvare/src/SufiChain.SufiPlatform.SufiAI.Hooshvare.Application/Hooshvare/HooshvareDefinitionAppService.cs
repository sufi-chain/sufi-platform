using Microsoft.AspNetCore.Authorization;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiWorks.Ai;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

using SufiChain.SufiPlatform.Application.Dtos;

using SufiChain.SufiPlatform.Application.Services;

using System;

using System.Collections.Generic;

using System.Linq;

using System.Text.Json;

using System.Threading.Tasks;

using Volo.Abp;

using Volo.Abp.Settings;

using SufiChain.SufiPlatform.Features;

using SufiChain.SufiPlatform.Settings;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;

using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



[Authorize(AIHooshvarePermissions.Default)]

[RequiresFeature(SufiAiHooshvaresFeatures.Enable)]

public partial class HooshvareDefinitionAppService : SufiApplicationService, IHooshvareDefinitionAppService

{

    protected IHooshvareDefinitionRepository Repository { get; }

    protected HooshvareDefinitionManager Manager { get; }

    protected HooshvareBusinessLocalizationService BusinessLocalization { get; }

    protected IHooshvareWorkspaceResolver WorkspaceResolver { get; }

    protected IHooshvareDefinitionOverrideRepository OverrideRepository { get; }

    protected HooshvareEffectiveConfigurationResolver EffectiveConfigurationResolver { get; }

    protected ISettingsStore SettingsStore { get; }

    protected IMCPToolRegistry McpToolRegistry { get; }

    protected IHelpDeskRagProjectCatalogIntegrationService? HelpDeskRagCatalog =>

        LazyServiceProvider.LazyGetService<IHelpDeskRagProjectCatalogIntegrationService>();



    private const int MaxPinnedHooshvares = 40;



    public HooshvareDefinitionAppService(

        IHooshvareDefinitionRepository repository,

        HooshvareDefinitionManager manager,

        HooshvareBusinessLocalizationService businessLocalization,

        IHooshvareWorkspaceResolver workspaceResolver,

        IHooshvareDefinitionOverrideRepository overrideRepository,

        HooshvareEffectiveConfigurationResolver effectiveConfigurationResolver,

        ISettingsStore settingsStore,

        IMCPToolRegistry mcpToolRegistry)

    {

        Repository = repository;

        Manager = manager;

        BusinessLocalization = businessLocalization;

        WorkspaceResolver = workspaceResolver;

        OverrideRepository = overrideRepository;

        EffectiveConfigurationResolver = effectiveConfigurationResolver;

        SettingsStore = settingsStore;

        McpToolRegistry = mcpToolRegistry;

        LocalizationResource = typeof(AIHooshvareResource);

    }



    public virtual async Task<HooshvareDefinitionDto> GetAsync(Guid id)

    {

        var definition = await Repository.GetAsync(id);

        await EnsureStaticLocalizationResourceAsync(definition);

        var binding = await WorkspaceResolver.FindAsync(definition.WorkspaceId);

        var dto = HooshvareDefinitionMapper.ToDto(
            definition,
            BusinessLocalization,
            binding?.WorkspaceName,
            binding != null);

        dto.HasActiveOverride = await OverrideRepository.FindByHooshvareAsync(definition.Id) != null;

        return dto;

    }



    public virtual async Task<PagedResultDto<HooshvareDefinitionListDto>> GetListAsync(GetHooshvareDefinitionsInput input)

    {

        var queryable = await Repository.GetQueryableAsync();

        var filter = input.Filter?.Trim();

        var filtered = queryable

            .Where(x => x.Key != PlatformHooshvareKeys.HooshvareCoach

                && x.Key != PlatformHooshvareKeys.HelpDeskOperatorAssist)

            .WhereIf(!string.IsNullOrWhiteSpace(filter), x =>

                x.DisplayName.Contains(filter!)

                || x.SourceModule.Contains(filter!)

                || (x.Key != null && x.Key.Contains(filter!)))

            .WhereIf(input.Kind.HasValue, x => x.Kind == input.Kind)

            .WhereIf(!string.IsNullOrWhiteSpace(input.Purpose), x => x.Purpose == input.Purpose)

            .WhereIf(!string.IsNullOrWhiteSpace(input.SourceModule), x => x.SourceModule == input.SourceModule)

            .WhereIf(!string.IsNullOrWhiteSpace(input.SourceModulePrefix), x => x.SourceModule.StartsWith(input.SourceModulePrefix!))

            .WhereIf(input.IsEnabled.HasValue, x => x.IsEnabled == input.IsEnabled)

            .WhereIf(input.IsPublic.HasValue, x => x.IsPublic == input.IsPublic);



        var totalCount = filtered.LongCount();

         var entities = filtered

            .OrderBy(x => x.Purpose)

            .ThenBy(x => x.DisplayName)

            .Skip(input.SkipCount)

            .Take(input.MaxResultCount)

            .ToList();



        foreach (var entity in entities)

        {

            await EnsureStaticLocalizationResourceAsync(entity);

        }



        var workspaceBindings = await ResolveWorkspaceBindingsAsync(entities);

        var items = entities

            .Select(entity =>
            {
                workspaceBindings.TryGetValue(entity.WorkspaceId, out var binding);
                return HooshvareDefinitionMapper.ToListDto(
                    entity,
                    BusinessLocalization,
                    binding?.WorkspaceName,
                    binding != null);
            })

            .ToList();

        foreach (var item in items)

        {

            item.HasActiveOverride = await OverrideRepository.FindByHooshvareAsync(item.Id) != null;

        }



        return new PagedResultDto<HooshvareDefinitionListDto>(totalCount, items);

    }



    public virtual async Task<List<Guid>> GetMyPinnedIdsAsync()

    {

        var userId = CurrentUser.Id ?? throw new BusinessException(AIHooshvareErrorCodes.NotAuthenticated);

        var json = await SettingsStore.GetOrNullAsync(

            AIHooshvareSettings.PinnedHooshvares,

            UserSettingValueProvider.ProviderName,

            userId.ToString());



        if (string.IsNullOrWhiteSpace(json))

        {

            return [];

        }



        try

        {

            return JsonSerializer.Deserialize<List<Guid>>(json) ?? [];

        }

        catch (JsonException)

        {

            return [];

        }

    }



    public virtual async Task SetPinnedAsync(Guid id, SetHooshvarePinnedInput input)

    {

        var userId = CurrentUser.Id ?? throw new BusinessException(AIHooshvareErrorCodes.NotAuthenticated);

        var existing = await Repository.FindByIdAsync(id);

        if (existing == null)

        {

            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound)

                .WithData("Id", id);

        }



        var pinnedIds = await GetMyPinnedIdsAsync();

        if (input.Pinned)

        {

            if (!pinnedIds.Contains(id))

            {

                if (pinnedIds.Count >= MaxPinnedHooshvares)

                {

                    throw new BusinessException(AIHooshvareErrorCodes.PinnedLimitReached);

                }



                pinnedIds.Add(id);

            }

        }

        else

        {

            pinnedIds.RemoveAll(item => item == id);

        }



        await SettingsStore.SetAsync(

            AIHooshvareSettings.PinnedHooshvares,

            JsonSerializer.Serialize(pinnedIds),

            UserSettingValueProvider.ProviderName,

            userId.ToString());

    }



    [Authorize(AIHooshvarePermissions.Create)]

    public virtual async Task<HooshvareDefinitionDto> CreateAsync(CreateHooshvareDefinitionDto input)

    {

        if (input.Kind == HooshvareKind.Agent)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration)
                .WithData("Kind", input.Kind.ToString());
        }

        await WorkspaceResolver.ResolveAsync(input.WorkspaceId);



        var definition = Manager.Create(

            input.SourceModule,

            input.DisplayName,

            input.Kind,

            input.Purpose,

            input.WorkspaceId,

            input.SystemPrompt,

            input.PersistChatSession,

            input.IsPublic,

            input.LocalizationResourceName);



        definition.SetDescription(input.Description);

        definition.SetShortcutPrompts(input.ShortcutPromptsJson);

        definition.SetRuntimeOptions(input.RuntimeOptions);

        definition.SetModelSelectionPolicy(input.AllowUserModelSelection, input.AllowedModelConfigurationIds);

        await ApplyAgentToolScopeAsync(definition, input.AgentToolScope);

        // Same persisted flags the list Status column reads (IsEnabled + IsPublic).
        if (input.IsEnabled)
        {
            definition.Enable();
        }
        else
        {
            definition.Disable();
        }



        await Repository.InsertAsync(definition, autoSave: true);

        var binding = await WorkspaceResolver.ResolveAsync(definition.WorkspaceId);

        var dto = HooshvareDefinitionMapper.ToDto(definition, BusinessLocalization, binding.WorkspaceName);

        dto.HasActiveOverride = false;

        return dto;

    }



    [Authorize(AIHooshvarePermissions.Edit)]

    public virtual async Task<HooshvareDefinitionDto> UpdateAsync(Guid id, UpdateHooshvareDefinitionDto input)

    {

        await WorkspaceResolver.ResolveAsync(input.WorkspaceId);



        var definition = await Repository.GetAsync(id);

        if (input.Kind == HooshvareKind.Agent && definition.Kind != HooshvareKind.Agent)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidPlaygroundConfiguration)
                .WithData("Kind", input.Kind.ToString());
        }

        if (definition.IsStatic

            && (definition.Kind != input.Kind

                || !string.Equals(definition.Purpose, input.Purpose, StringComparison.Ordinal)))

        {

            throw new BusinessException(AIHooshvareErrorCodes.SeedIdentityMismatch)

                .WithData("Key", definition.Key ?? string.Empty)

                .WithData("SourceModule", definition.SourceModule)

                .WithData("Purpose", definition.Purpose ?? string.Empty)

                .WithData("RequestedPurpose", input.Purpose ?? string.Empty)

                .WithData("Kind", definition.Kind)

                .WithData("RequestedKind", input.Kind);

        }



        definition.Rename(input.DisplayName);

        definition.SetDescription(input.Description);

        if (!definition.IsStatic)

        {

            definition.SetKind(input.Kind);

            definition.SetPurpose(input.Purpose);

        }



        // null = leave unchanged (Configure UI historically omitted this field and wiped

        // seeded business localization resources, leaving raw Hooshvare:… keys in the grid).

        if (input.LocalizationResourceName != null)

        {

            if (definition.IsStatic && string.IsNullOrWhiteSpace(input.LocalizationResourceName))

            {

                // Never clear the seeded resource name on static platform hooshvares.

            }

            else

            {

                definition.SetLocalizationResourceName(input.LocalizationResourceName);

            }

        }



        await EnsureStaticLocalizationResourceAsync(definition, persist: false);



        definition.SetWorkspaceId(input.WorkspaceId);

        definition.SetVisibility(input.IsPublic);

        definition.SetPersistence(input.PersistChatSession);

        definition.SetShortcutPrompts(input.ShortcutPromptsJson);

        definition.SetRuntimeOptions(input.RuntimeOptions);

        definition.SetModelSelectionPolicy(input.AllowUserModelSelection, input.AllowedModelConfigurationIds);

        await ApplyAgentToolScopeAsync(definition, input.AgentToolScope);

        if (!string.Equals(definition.SystemPrompt, input.SystemPrompt, StringComparison.Ordinal))

        {

            await CheckPolicyAsync(AIHooshvarePermissions.ManagePrompts);

            definition.SetPrompt(input.SystemPrompt);

        }



        if (input.IsEnabled)

        {

            definition.Enable();

        }

        else

        {

            definition.Disable();

        }



        await Repository.UpdateAsync(definition, autoSave: true);

        await SyncOverrideRuntimePolicyAsync(definition, input);

        var binding = await WorkspaceResolver.ResolveAsync(definition.WorkspaceId);

        var dto = HooshvareDefinitionMapper.ToDto(definition, BusinessLocalization, binding.WorkspaceName);

        dto.HasActiveOverride = await OverrideRepository.FindByHooshvareAsync(definition.Id) != null;

        return dto;

    }



    [Authorize(AIHooshvarePermissions.Delete)]

    public virtual async Task DeleteAsync(Guid id)

    {

        var definition = await Repository.GetAsync(id);

        if (definition.IsStatic)

        {

            throw new BusinessException(AIHooshvareErrorCodes.StaticHooshvareCannotBeDeleted)

                .WithData("Id", id)

                .WithData("Key", definition.Key ?? string.Empty);

        }



        await Repository.DeleteAsync(id, autoSave: true);

    }



    public virtual async Task<List<HooshvarePlaygroundMcpToolDto>> GetAvailableMcpToolsAsync()

    {

        var tools = await McpToolRegistry.GetCatalogAsync();

        return tools

            .Where(tool => !string.IsNullOrWhiteSpace(tool.Name))

            .OrderBy(tool => tool.Name, StringComparer.OrdinalIgnoreCase)

            .Select(tool => new HooshvarePlaygroundMcpToolDto

            {

                Name = tool.Name,

                Description = tool.Description,

                Source = tool.Source,

                ReadOnly = McpToolReadOnlyIndex.IsReadOnly(tool.Name)

            })

            .ToList();

    }



    public virtual async Task<List<HooshvarePlaygroundRagProjectDto>> GetAvailableRagProjectsAsync()

    {

        if (HelpDeskRagCatalog == null)

        {

            return [];

        }



        try

        {

            var projects = await HelpDeskRagCatalog.GetCatalogAsync();

            return projects

                .Select(project => new HooshvarePlaygroundRagProjectDto

                {

                    Id = project.Id,

                    Name = project.Name,

                    Slug = project.Slug,

                    IsActive = project.IsActive,

                    SourceName = project.SourceName,

                    IsRagReady = project.IsRagReady,

                    HasRagIndexingAssignment = project.HasRagIndexingAssignment,

                    RagIndexingHooshvareId = project.RagIndexingHooshvareId,

                    ReadinessMessage = project.ReadinessMessage

                })

                .ToList();

        }

        catch (Exception exception)

        {

            Logger.LogWarning(exception, "Unable to load HelpDesk RAG projects for hooshvare create/edit.");

            return [];

        }

    }



    /// <summary>
    /// AGT-13 / #384: refuse Agent tool-scope binding while Agents is off.
    /// Empty is a no-op; Inherit still clears a leftover scope.
    /// </summary>
    protected virtual async Task ApplyAgentToolScopeAsync(HooshvareDefinition definition, string? agentToolScope)
    {
        if (agentToolScope.IsNullOrWhiteSpace())
        {
            return;
        }

        var normalized = HooshvareAgentToolScopeValues.Normalize(agentToolScope, out var isValid);
        if (!isValid)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope)
                .WithData("AgentToolScope", agentToolScope);
        }

        if (normalized is not null
            && !await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents))
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentNotInPlan)
                .WithData("Feature", SufiAiHooshvaresFeatures.Agents);
        }

        definition.SetAgentToolScope(agentToolScope);
    }

    protected virtual async Task EnsureStaticLocalizationResourceAsync(

        HooshvareDefinition definition,

        bool persist = true)

    {

        if (!definition.IsStatic || !string.IsNullOrWhiteSpace(definition.LocalizationResourceName))

        {

            return;

        }



        var resourceName = PlatformHooshvareKeys.GetLocalizationResourceNameOrNull(definition.Key);

        if (string.IsNullOrWhiteSpace(resourceName))

        {

            return;

        }



        definition.SetLocalizationResourceName(resourceName);

        if (persist)

        {

            await Repository.UpdateAsync(definition, autoSave: true);

        }

    }



    protected virtual async Task<Dictionary<Guid, HooshvareWorkspaceBinding?>> ResolveWorkspaceBindingsAsync(
        IReadOnlyList<HooshvareDefinition> entities)
    {
        var resolved = await WorkspaceResolver.FindManyAsync(entities.Select(x => x.WorkspaceId));
        return resolved.ToDictionary(pair => pair.Key, pair => pair.Value);
    }



    /// <summary>

    /// Runtime reads UseRag from a playground override when one exists. HooshvaresPage writes the

    /// definition, so an older override with UseRag=false would silently skip RAG. Keep them aligned.

    /// </summary>

    protected virtual async Task SyncOverrideRuntimePolicyAsync(

        HooshvareDefinition definition,

        UpdateHooshvareDefinitionDto input)

    {

        var definitionOverride = await OverrideRepository.FindByHooshvareAsync(definition.Id);

        if (definitionOverride == null)

        {

            return;

        }



        var current = EffectiveConfigurationResolver.Deserialize(definitionOverride.ConfigurationJson);

        var runtimeOptions = input.RuntimeOptions ?? new HooshvareRuntimeOptions();

        current.WorkspaceId = input.WorkspaceId;

        current.SystemPrompt = input.SystemPrompt;

        current.Temperature = runtimeOptions.Temperature;

        current.UseWebSearch = runtimeOptions.UseWebSearch;

        current.WebSearchMaxResults = runtimeOptions.WebSearchMaxResults;

        current.WebSearchMaxPagesToFetch = runtimeOptions.WebSearchMaxPagesToFetch;

        current.UseRag = runtimeOptions.UseRag;

        current.RagTopK = runtimeOptions.RagTopK;

        current.RagMinSimilarity = runtimeOptions.RagMinSimilarity;

        current.RagArticleExpandMinSimilarity = runtimeOptions.RagArticleExpandMinSimilarity;

        current.RagArticleExpandMaxResults = runtimeOptions.RagArticleExpandMaxResults;

        current.RagSourceName = runtimeOptions.RagSourceName;

        current.RagFilterByProjectId = runtimeOptions.RagFilterByProjectId;

        current.RagMetadataFilters = HooshvareRagRuntimeOptionsDefaults.NormalizeMetadataFilters(

            runtimeOptions.RagMetadataFilters);

        current.UseMcpTools = runtimeOptions.UseMcpTools;

        current.AllowedMcpToolNames = (runtimeOptions.AllowedMcpToolNames ?? []).ToList();

        current.AllowComposerEmoji = runtimeOptions.AllowComposerEmoji;

        current.AllowComposerAudio = runtimeOptions.AllowComposerAudio;

        current.AllowComposerAttachment = runtimeOptions.AllowComposerAttachment;

        current.AllowComposerContext = runtimeOptions.AllowComposerContext;



        var fingerprint = EffectiveConfigurationResolver.Fingerprint(

            EffectiveConfigurationResolver.FromDefinition(definition));

        definitionOverride.SetConfiguration(

            EffectiveConfigurationResolver.Serialize(current),

            definition.EntityVersion,

            fingerprint);

        await OverrideRepository.UpdateAsync(definitionOverride, autoSave: true);

    }

}

