using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Integration;

/// <summary>
/// Cross-module registry facade over <see cref="IPlatformHooshvareResolver"/> and the definition repository.
/// </summary>
[RequiresFeature(SufiAiHooshvaresFeatures.Enable)]
public class HooshvareRegistryIntegrationService : SufiApplicationService, IHooshvareRegistryIntegrationService
{
    protected IPlatformHooshvareResolver PlatformHooshvareResolver { get; }
    protected IHooshvareDefinitionRepository Repository { get; }
    protected HooshvareAvailabilityChecker AvailabilityChecker { get; }

    public HooshvareRegistryIntegrationService(
        IPlatformHooshvareResolver platformHooshvareResolver,
        IHooshvareDefinitionRepository repository,
        HooshvareAvailabilityChecker availabilityChecker)
    {
        PlatformHooshvareResolver = platformHooshvareResolver;
        Repository = repository;
        AvailabilityChecker = availabilityChecker;
        LocalizationResource = typeof(AIHooshvareResource);
    }

    public virtual async Task<HooshvareRegistryRuntimeDto> GetByKeyAsync(string key)
    {
        var runtime = await PlatformHooshvareResolver.GetRuntimeDefinitionByKeyAsync(key);
        return new HooshvareRegistryRuntimeDto
        {
            Id = runtime.Id,
            Key = runtime.Key,
            SourceModule = runtime.SourceModule,
            DisplayName = runtime.DisplayName,
            IsEnabled = runtime.IsEnabled
        };
    }

    public virtual async Task<Guid> GetIdByKeyAsync(string key)
    {
        return await PlatformHooshvareResolver.GetRuntimeIdByKeyAsync(key);
    }

    public virtual async Task<List<HooshvareRegistryItemDto>> GetListAsync(
        HooshvareKind? kind = null,
        string? purpose = null,
        bool includePublicOnly = false)
    {
        var queryable = await Repository.GetQueryableAsync();
        var candidates = queryable
            .Where(x => x.IsEnabled)
            .WhereIf(includePublicOnly, x => x.IsPublic)
            .WhereIf(kind.HasValue, x => x.Kind == kind)
            .WhereIf(!string.IsNullOrWhiteSpace(purpose), x => x.Purpose == purpose)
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

        return entities
            .Select(entity => new HooshvareRegistryItemDto
            {
                Id = entity.Id,
                Key = entity.Key,
                SourceModule = entity.SourceModule,
                DisplayName = entity.DisplayName,
                Kind = entity.Kind,
                Purpose = entity.Purpose,
                IsPublic = entity.IsPublic,
                IsEnabled = entity.IsEnabled
            })
            .ToList();
    }
}
