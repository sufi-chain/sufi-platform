using Microsoft.Extensions.Configuration;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class KnowledgeBasePublicUrlResolver : IKnowledgeBasePublicUrlResolver, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ITenantRepository _tenants;
    private readonly IConfiguration _configuration;

    public KnowledgeBasePublicUrlResolver(
        ICurrentTenant currentTenant,
        ITenantRepository tenants,
        IConfiguration configuration)
    {
        _currentTenant = currentTenant;
        _tenants = tenants;
        _configuration = configuration;
    }

    public virtual async Task<string?> ResolveBaseAsync()
    {
        var customHost = await CustomHostAsync();
        return KnowledgeBasePublicBaseUrl.Resolve(
            _configuration[KnowledgeBasePublicBaseUrl.PublicHostUrlKey],
            _configuration[KnowledgeBasePublicBaseUrl.PublicHostRootUrlKey],
            customHost);
    }

    private async Task<string?> CustomHostAsync()
    {
        if (_currentTenant.Id is not Guid tenantId)
        {
            return null;
        }

        var tenant = await _tenants.FindAsync(tenantId, includeDetails: true);
        return tenant?.Domains
            .Where(domain => domain.Type == TenantDomainType.Custom && domain.IsActive && domain.IsVerified)
            .OrderBy(domain => domain.CreationTime)
            .Select(domain => domain.Host)
            .FirstOrDefault(host => !string.IsNullOrWhiteSpace(host));
    }
}
