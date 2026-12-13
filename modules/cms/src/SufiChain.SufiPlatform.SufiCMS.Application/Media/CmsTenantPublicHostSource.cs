using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

public class CmsTenantPublicHostSource : ICmsTenantPublicHostSource, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ITenantDomainStore _domains;
    private readonly ILogger<CmsTenantPublicHostSource> _logger;

    public CmsTenantPublicHostSource(
        ICurrentTenant currentTenant,
        ITenantDomainStore domains,
        ILogger<CmsTenantPublicHostSource> logger)
    {
        _currentTenant = currentTenant;
        _domains = domains;
        _logger = logger;
    }

    public virtual async Task<CmsTenantPublicHost> GetCurrentAsync()
    {
        if (_currentTenant.Id is not Guid tenantId)
        {
            return new CmsTenantPublicHost();
        }

        try
        {
            var hosts = await _domains.ListPublicHostsAsync();
            var record = hosts.FirstOrDefault(item => item.TenantId == tenantId);
            if (record == null)
            {
                return new CmsTenantPublicHost
                {
                    Label = CmsPublicHostDirectory.TenantLabel(_currentTenant.Name, null)
                };
            }

            return new CmsTenantPublicHost
            {
                Label = CmsPublicHostDirectory.TenantLabel(record.PrimarySubdomain, record.NormalizedName)
                    ?? CmsPublicHostDirectory.TenantLabel(record.Name, null),
                CustomDomain = record.CustomHosts.FirstOrDefault(host => !string.IsNullOrWhiteSpace(host))
            };
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "CMS public media URL is using the tenant name without a domain lookup.");
            return new CmsTenantPublicHost
            {
                Label = CmsPublicHostDirectory.TenantLabel(_currentTenant.Name, null)
            };
        }
    }
}
