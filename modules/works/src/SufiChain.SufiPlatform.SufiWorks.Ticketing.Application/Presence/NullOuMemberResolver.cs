using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;

/// <summary>
/// Default no-op OU member resolver. Returns an empty member list so auto-assignment
/// finds no eligible agent when Identity IntegrationService is not wired.
/// Replaced at runtime by <c>IdentityOuMemberResolver</c> when Ticketing Application
/// loads with Identity Application.Contracts.
/// </summary>
public class NullOuMemberResolver : IOuMemberResolver, ITransientDependency
{
    public Task<List<Guid>> GetMemberUserIdsAsync(Guid? organizationUnitId, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<Guid>());
    }
}
