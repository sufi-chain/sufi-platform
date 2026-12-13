using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public interface ICmsCustomDomainRepository : IRepository<CmsCustomDomain, Guid>
{
    Task<CmsCustomDomain?> FindByTenantAndHostAsync(Guid tenantId, string host, CancellationToken cancellationToken = default);

    Task<CmsCustomDomain?> FindVerifiedByHostAsync(string host, CancellationToken cancellationToken = default);

    Task<List<CmsCustomDomain>> GetVerifiedListAsync(CancellationToken cancellationToken = default);
}
