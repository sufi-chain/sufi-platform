using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Blocks workspace deletion while a hooshvare that is not soft-deleted still binds that workspace.
/// Disabled hooshvares still count, because the definition remains and can be turned back on.
/// Conversation sessions and turns are history and do not count.
/// Help Desk workspace assignments store a hooshvare id, so they are covered by this check.
/// </summary>
[ExposeServices(typeof(IAiWorkspaceUsageChecker))]
public class HooshvareWorkspaceUsageChecker : IAiWorkspaceUsageChecker, ITransientDependency
{
    private readonly IHooshvareDefinitionRepository _definitionRepository;
    private readonly IHooshvareDefinitionOverrideRepository _overrideRepository;
    private readonly HooshvareEffectiveConfigurationResolver _configurationResolver;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _asyncExecuter;

    public HooshvareWorkspaceUsageChecker(
        IHooshvareDefinitionRepository definitionRepository,
        IHooshvareDefinitionOverrideRepository overrideRepository,
        HooshvareEffectiveConfigurationResolver configurationResolver,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter asyncExecuter)
    {
        _definitionRepository = definitionRepository;
        _overrideRepository = overrideRepository;
        _configurationResolver = configurationResolver;
        _dataFilter = dataFilter;
        _asyncExecuter = asyncExecuter;
    }

    public virtual async Task<IReadOnlyList<AiWorkspaceUsage>> FindActiveUsagesAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        if (workspaceId == Guid.Empty)
        {
            return Array.Empty<AiWorkspaceUsage>();
        }

        using (_dataFilter.Disable<IMultiTenant>())
        {
            var definitionIds = await _asyncExecuter.ToListAsync(
                (await _definitionRepository.GetQueryableAsync())
                    .Where(definition => definition.WorkspaceId == workspaceId)
                    .Select(definition => definition.Id),
                cancellationToken);

            var boundIds = definitionIds.ToHashSet();
            var overrides = await _asyncExecuter.ToListAsync(
                await _overrideRepository.GetQueryableAsync(),
                cancellationToken);

            if (overrides.Count > 0)
            {
                var candidateIds = overrides
                    .Where(definitionOverride => UsesWorkspace(definitionOverride, workspaceId))
                    .Select(definitionOverride => definitionOverride.HooshvareId)
                    .Distinct()
                    .ToList();

                if (candidateIds.Count > 0)
                {
                    var liveOverrideHooshvareIds = await _asyncExecuter.ToListAsync(
                        (await _definitionRepository.GetQueryableAsync())
                            .Where(definition => candidateIds.Contains(definition.Id))
                            .Select(definition => definition.Id),
                        cancellationToken);

                    foreach (var hooshvareId in liveOverrideHooshvareIds)
                    {
                        boundIds.Add(hooshvareId);
                    }
                }
            }

            if (boundIds.Count == 0)
            {
                return Array.Empty<AiWorkspaceUsage>();
            }

            return new List<AiWorkspaceUsage>
            {
                new()
                {
                    RelationKey = AiWorkspaceUsageRelations.Hooshvare,
                    ActiveCount = boundIds.Count
                }
            };
        }
    }

    protected virtual bool UsesWorkspace(HooshvareDefinitionOverride definitionOverride, Guid workspaceId)
    {
        try
        {
            return _configurationResolver.Deserialize(definitionOverride.ConfigurationJson).WorkspaceId == workspaceId;
        }
        catch (Volo.Abp.BusinessException)
        {
            return definitionOverride.ConfigurationJson.Contains(workspaceId.ToString(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
