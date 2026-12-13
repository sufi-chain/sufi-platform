using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class PlatformHooshvareResolver : IPlatformHooshvareResolver
{
    protected IHooshvareDefinitionRepository Repository { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected HooshvareAvailabilityChecker AvailabilityChecker { get; }
    protected IranMcpJobHooshvareAccess? JobAccess { get; }

    public PlatformHooshvareResolver(
        IHooshvareDefinitionRepository repository,
        ICurrentTenant currentTenant,
        HooshvareAvailabilityChecker availabilityChecker,
        IranMcpJobHooshvareAccess? jobAccess = null)
    {
        Repository = repository;
        CurrentTenant = currentTenant;
        AvailabilityChecker = availabilityChecker;
        JobAccess = jobAccess;
    }

    public virtual async Task<Guid> GetRuntimeIdByKeyAsync(
        string hooshvareKey,
        CancellationToken cancellationToken = default)
    {
        var definition = await GetRuntimeDefinitionByKeyAsync(hooshvareKey, cancellationToken);
        return definition.Id;
    }

    public virtual async Task<Guid> TryGetRuntimeIdByKeyAsync(
        string hooshvareKey,
        CancellationToken cancellationToken = default)
    {
        Check.NotNullOrWhiteSpace(hooshvareKey, nameof(hooshvareKey));

        var definition = await FindVisibleDefinitionAsync(hooshvareKey, cancellationToken);
        if (definition == null)
        {
            return Guid.Empty;
        }

        if (!await AvailabilityChecker.IsAvailableAsync(definition))
        {
            return Guid.Empty;
        }

        return definition.Id;
    }

    public virtual async Task<PlatformHooshvareRuntimeDto> GetRuntimeDefinitionByKeyAsync(
        string hooshvareKey,
        CancellationToken cancellationToken = default)
    {
        Check.NotNullOrWhiteSpace(hooshvareKey, nameof(hooshvareKey));

        var definition = await FindVisibleDefinitionAsync(hooshvareKey, cancellationToken);
        if (definition == null)
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound)
                .WithData("Key", hooshvareKey)
                .WithData("TenantId", CurrentTenant.Id ?? (object)string.Empty);
        }

        if (!await AvailabilityChecker.IsAvailableAsync(definition))
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareDisabled)
                .WithData("Key", hooshvareKey);
        }

        return ToRuntimeDto(definition);
    }

    public virtual async Task<PlatformHooshvareRuntimeDto?> FindDefinitionByKeyAsync(
        string hooshvareKey,
        CancellationToken cancellationToken = default)
    {
        Check.NotNullOrWhiteSpace(hooshvareKey, nameof(hooshvareKey));

        var definition = await FindVisibleDefinitionAsync(hooshvareKey, cancellationToken);
        if (definition == null)
        {
            return null;
        }

        return ToRuntimeDto(definition);
    }

    /// <summary>
    /// The current tenant's row, or the host Iran MCP job row when that feature is on.
    /// A tenant without the feature does not receive a copy and does not see the host row.
    /// </summary>
    protected virtual async Task<HooshvareDefinition?> FindVisibleDefinitionAsync(
        string hooshvareKey,
        CancellationToken cancellationToken)
    {
        var definition = await Repository.FindByKeyAsync(hooshvareKey, CurrentTenant.Id, cancellationToken);
        if ((definition == null || definition.IsDeleted)
            && CurrentTenant.Id.HasValue
            && JobAccess != null
            && IranMcpJobHooshvareAccess.IsJobKey(hooshvareKey)
            && await JobAccess.IsEnabledAsync())
        {
            definition = await Repository.FindByKeyAsync(hooshvareKey, tenantId: null, cancellationToken);
        }

        if (definition == null || definition.IsDeleted)
        {
            return null;
        }

        return definition;
    }

    protected virtual PlatformHooshvareRuntimeDto ToRuntimeDto(HooshvareDefinition definition)
    {
        return new PlatformHooshvareRuntimeDto
        {
            Id = definition.Id,
            Key = definition.Key,
            SourceModule = definition.SourceModule,
            DisplayName = definition.DisplayName,
            IsEnabled = definition.IsEnabled
        };
    }
}
