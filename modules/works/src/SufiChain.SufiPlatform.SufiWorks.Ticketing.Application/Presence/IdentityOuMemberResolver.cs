using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using SufiChain.SufiPlatform.Identity.Integration;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;

/// <summary>
/// Resolves OU members via Identity's organization unit IntegrationService
/// (no Identity.Domain repository coupling).
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IOuMemberResolver))]
public class IdentityOuMemberResolver : IOuMemberResolver, ITransientDependency
{
    protected IOrganizationUnitIntegrationService OrganizationUnitIntegrationService { get; }

    public IdentityOuMemberResolver(IOrganizationUnitIntegrationService organizationUnitIntegrationService)
    {
        OrganizationUnitIntegrationService = organizationUnitIntegrationService;
    }

    public virtual async Task<List<Guid>> GetMemberUserIdsAsync(
        Guid? organizationUnitId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        if (organizationUnitId == null || organizationUnitId == Guid.Empty)
        {
            return [];
        }

        return await OrganizationUnitIntegrationService.GetMemberUserIdsAsync(organizationUnitId.Value);
    }
}
