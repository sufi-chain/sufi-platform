using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Data;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Assigns the default AI workspace to static hooshvares that are unbound.
/// On the host, also rebinds a static hooshvare whose workspace is outside the host scope.
/// </summary>
public class PlatformHooshvareWorkspaceAlignmentDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    protected IHooshvareDefinitionRepository Repository { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IDefaultAiWorkspaceSeeder DefaultAiWorkspaceSeeder { get; }
    protected ISufiAIWorkspaceCatalog WorkspaceCatalog { get; }
    protected ILogger<PlatformHooshvareWorkspaceAlignmentDataSeedContributor> Logger { get; }

    public PlatformHooshvareWorkspaceAlignmentDataSeedContributor(
        IHooshvareDefinitionRepository repository,
        ICurrentTenant currentTenant,
        IDefaultAiWorkspaceSeeder defaultAiWorkspaceSeeder,
        ISufiAIWorkspaceCatalog workspaceCatalog,
        ILogger<PlatformHooshvareWorkspaceAlignmentDataSeedContributor> logger)
    {
        Repository = repository;
        CurrentTenant = currentTenant;
        DefaultAiWorkspaceSeeder = defaultAiWorkspaceSeeder;
        WorkspaceCatalog = workspaceCatalog;
        Logger = logger;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context?.TenantId))
        {
            // The parameterless seeder skips an ambient tenant. The seed-context id is the request.
            var defaultWorkspaceId = context?.TenantId == null
                ? await DefaultAiWorkspaceSeeder.EnsureDefaultWorkspaceAsync()
                : await DefaultAiWorkspaceSeeder.EnsureDefaultWorkspaceAsync(context.TenantId);
            if (!defaultWorkspaceId.HasValue)
            {
                Logger.LogDebug(
                    "No default AI workspace is available; unbound hooshvares stay unassigned for tenant {TenantId}.",
                    context?.TenantId);
                return;
            }

            var definitions = await Repository.GetListAsync();
            foreach (var definition in definitions.Where(item => item.IsStatic))
            {
                if (!await NeedsDefaultWorkspaceAsync(definition))
                {
                    continue;
                }

                definition.SetWorkspaceId(defaultWorkspaceId.Value);
                await Repository.UpdateAsync(definition, autoSave: true);
                Logger.LogInformation(
                    "Assigned default workspace '{WorkspaceId}' to unbound hooshvare '{HooshvareKey}' for tenant {TenantId}.",
                    defaultWorkspaceId.Value,
                    definition.Key,
                    context?.TenantId);
            }
        }
    }

    /// <summary>
    /// Unbound static hooshvares take the default workspace. On the host, a static
    /// hooshvare whose workspace is missing from the host scope is rebound too.
    /// A tenant keeps a workspace id that is already set.
    /// </summary>
    protected virtual async Task<bool> NeedsDefaultWorkspaceAsync(HooshvareDefinition definition)
    {
        if (definition.WorkspaceId == Guid.Empty)
        {
            return true;
        }

        if (CurrentTenant.Id != null)
        {
            return false;
        }

        var bound = await WorkspaceCatalog.FindByIdAsync(definition.WorkspaceId);
        return bound == null;
    }
}
