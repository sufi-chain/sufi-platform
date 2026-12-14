using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.DataSeed;

/// <summary>
/// Grants Communication permissions to the global admin role.
/// </summary>
public class RoleAndPermissionsDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string AdminRoleName = "admin";

    private readonly IPermissionDataSeeder _permissionDataSeeder;
    private readonly ILogger<RoleAndPermissionsDataSeedContributor> _logger;

    public RoleAndPermissionsDataSeedContributor(
        IPermissionDataSeeder permissionDataSeeder,
        ILogger<RoleAndPermissionsDataSeedContributor> logger)
    {
        _permissionDataSeeder = permissionDataSeeder;
        _logger = logger;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        var allPermissions = SufiComPermissions.GetAll().ToHashSet();

        _logger.LogInformation(
            "Seeding {PermissionCount} Communication permissions for Admin role",
            allPermissions.Count);

        await _permissionDataSeeder.SeedAsync(
            RolePermissionValueProvider.ProviderName,
            AdminRoleName,
            allPermissions,
            context?.TenantId);
    }
}
