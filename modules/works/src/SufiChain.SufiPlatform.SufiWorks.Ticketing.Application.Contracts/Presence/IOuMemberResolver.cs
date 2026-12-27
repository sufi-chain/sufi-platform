namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;

/// <summary>
/// Resolves the user ids that belong to an Organization Unit (team). Decouples
/// Ticketing from Identity Domain; production uses <c>IdentityOuMemberResolver</c>
/// calling <c>IOrganizationUnitIntegrationService</c>.
/// </summary>
public interface IOuMemberResolver
{
    Task<List<Guid>> GetMemberUserIdsAsync(Guid? organizationUnitId, Guid? tenantId = null, CancellationToken cancellationToken = default);
}
