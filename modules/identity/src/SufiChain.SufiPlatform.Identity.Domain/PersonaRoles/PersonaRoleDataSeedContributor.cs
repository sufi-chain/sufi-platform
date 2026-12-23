using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.Identity.PersonaRoles;

/// <summary>
/// Creates the configured core staff roles and opt-in business pack personas and grants their permissions.
/// Additive and idempotent: existing roles and grants are kept, nothing is deleted, and admin/user are never touched.
/// </summary>
public class PersonaRoleDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    protected IConfiguration Configuration { get; }
    protected IIdentityRoleRepository RoleRepository { get; }
    protected IdentityRoleManager RoleManager { get; }
    protected ILookupNormalizer LookupNormalizer { get; }
    protected IPermissionDataSeeder PermissionDataSeeder { get; }
    protected IGuidGenerator GuidGenerator { get; }

    public PersonaRoleDataSeedContributor(
        IConfiguration configuration,
        IIdentityRoleRepository roleRepository,
        IdentityRoleManager roleManager,
        ILookupNormalizer lookupNormalizer,
        IPermissionDataSeeder permissionDataSeeder,
        IGuidGenerator guidGenerator)
    {
        Configuration = configuration;
        RoleRepository = roleRepository;
        RoleManager = roleManager;
        LookupNormalizer = lookupNormalizer;
        PermissionDataSeeder = permissionDataSeeder;
        GuidGenerator = guidGenerator;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = PersonaSeedSettings.FromConfiguration(Configuration);
        var roleNames = PersonaRoleCatalog.GetRoleNames(settings);
        if (roleNames.Count == 0)
        {
            return;
        }

        foreach (var roleName in roleNames)
        {
            var normalizedName = LookupNormalizer.NormalizeName(roleName);
            var existing = await RoleRepository.FindByNormalizedNameAsync(normalizedName, includeDetails: false);
            if (existing == null)
            {
                var role = new IdentityRole(GuidGenerator.Create(), roleName, context.TenantId)
                {
                    IsStatic = false,
                    IsPublic = true
                };

                (await RoleManager.CreateAsync(role)).CheckErrors();
            }

            await PermissionDataSeeder.SeedAsync(
                RolePermissionValueProvider.ProviderName,
                roleName,
                PersonaRoleCatalog.GetPermissions(roleName),
                context.TenantId);
        }
    }
}
