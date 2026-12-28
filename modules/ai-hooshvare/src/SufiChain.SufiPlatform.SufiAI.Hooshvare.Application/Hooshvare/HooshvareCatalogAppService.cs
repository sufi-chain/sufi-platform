using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using System;
using System.Threading.Tasks;
using Volo.Abp;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

[RequiresFeature(SufiAiHooshvaresFeatures.Enable)]
[Authorize(AIHooshvarePermissions.Use)]
public class HooshvareCatalogAppService : SufiApplicationService, IHooshvareCatalogAppService
{
    protected IHooshvareDefinitionRepository Repository { get; }
    protected HooshvareBusinessLocalizationService BusinessLocalization { get; }
    protected IHooshvareWorkspaceResolver WorkspaceResolver { get; }
    protected HooshvareAvailabilityChecker AvailabilityChecker { get; }

    public HooshvareCatalogAppService(
        IHooshvareDefinitionRepository repository,
        HooshvareBusinessLocalizationService businessLocalization,
        IHooshvareWorkspaceResolver workspaceResolver,
        HooshvareAvailabilityChecker availabilityChecker)
    {
        Repository = repository;
        BusinessLocalization = businessLocalization;
        WorkspaceResolver = workspaceResolver;
        AvailabilityChecker = availabilityChecker;
        LocalizationResource = typeof(AIHooshvareResource);
    }

    public virtual async Task<HooshvareCatalogItemDto> GetAsync(Guid id)
    {
        var definition = await GetEnabledDefinitionAsync(id);
        return await MapCatalogDtoAsync(definition);
    }

    public virtual async Task<HooshvareCatalogItemDto> FindExistingAsync(Guid id)
    {
        var definition = await Repository.GetAsync(id);
        return await MapCatalogDtoAsync(definition);
    }

    public virtual async Task<HooshvareCatalogItemDto> GetByKeyAsync(string key)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key));

        var definition = await Repository.FindByKeyAsync(key, CurrentTenant.Id);
        if (definition == null
            || definition.IsDeleted
            || !definition.IsEnabled
            || PlatformHooshvareKeys.IsHiddenFromAdminCatalog(definition.Key))
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound)
                .WithData("Key", key)
                .WithData("TenantId", CurrentTenant.Id ?? (object)string.Empty);
        }

        return await MapCatalogDtoAsync(definition);
    }

    public virtual async Task<List<HooshvareCatalogItemDto>> GetListAsync(GetHooshvareCatalogInput input)
    {
        var queryable = await Repository.GetQueryableAsync();
        var candidates = queryable
            .Where(x => x.IsEnabled)
            .Where(x => x.Key != PlatformHooshvareKeys.HooshvareCoach
                && x.Key != PlatformHooshvareKeys.HelpDeskOperatorAssist)
            .WhereIf(input.IncludePublicOnly, x => x.IsPublic)
            .WhereIf(input.Kind.HasValue, x => x.Kind == input.Kind)
            .WhereIf(!string.IsNullOrWhiteSpace(input.Purpose), x => x.Purpose == input.Purpose)
            .OrderBy(x => x.DisplayName)
            .ToList();
        var entities = new List<HooshvareDefinition>();
        foreach (var candidate in candidates)
        {
            if (await AvailabilityChecker.IsAvailableAsync(candidate))
            {
                entities.Add(candidate);
            }
        }

        var workspaceNames = await ResolveWorkspaceNamesAsync(entities);
        return entities
            .Select(entity => HooshvareDefinitionMapper.ToCatalogDto(
                entity,
                BusinessLocalization,
                workspaceNames.GetValueOrDefault(entity.WorkspaceId)))
            .ToList();
    }

    protected virtual async Task<HooshvareDefinition> GetEnabledDefinitionAsync(Guid id)
    {
        var definition = await Repository.GetAsync(id);
        if (PlatformHooshvareKeys.IsHiddenFromAdminCatalog(definition.Key)
            || !await AvailabilityChecker.IsAvailableAsync(definition))
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareDisabled)
                .WithData("Id", id);
        }

        return definition;
    }

    protected virtual async Task<HooshvareCatalogItemDto> MapCatalogDtoAsync(HooshvareDefinition definition)
    {
        var binding = await WorkspaceResolver.ResolveAsync(definition.WorkspaceId);
        var dto = HooshvareDefinitionMapper.ToCatalogDto(definition, BusinessLocalization, binding.WorkspaceName);
        // Report the workspace that will actually run. A missing or host-only id
        // becomes the tenant's inherited projection. A tenant workspace that resolved
        // by id keeps its own id.
        dto.WorkspaceId = binding.WorkspaceId;
        return dto;
    }

    protected virtual async Task<Dictionary<Guid, string>> ResolveWorkspaceNamesAsync(IReadOnlyList<HooshvareDefinition> entities)
    {
        var result = new Dictionary<Guid, string>();
        foreach (var workspaceId in entities.Select(x => x.WorkspaceId).Distinct())
        {
            try
            {
                var binding = await WorkspaceResolver.ResolveAsync(workspaceId);
                result[workspaceId] = binding.WorkspaceName;
            }
            catch (BusinessException)
            {
                result[workspaceId] = string.Empty;
            }
        }

        return result;
    }
}
