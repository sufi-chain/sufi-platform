using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.UI.Navigation.Urls;

namespace SufiChain.SufiPlatform.ShortLinks;

/// <summary>
/// The class name does not match <see cref="IShortLinkPublicOriginResolver"/>, so conventional
/// registration would expose only the concrete type. CRM invitation links resolve the interface.
/// IncludeSelf keeps the concrete registration <c>ShortUrlAppService</c> already depends on,
/// and ABP still intercepts the virtual members.
/// </summary>
[ExposeServices(typeof(IShortLinkPublicOriginResolver), IncludeSelf = true)]
public class ShortLinkPublicUrlResolver : IShortLinkPublicOriginResolver, ITransientDependency
{
    private readonly IOptions<AppUrlOptions> _appUrls;
    private readonly IConfiguration _configuration;
    private readonly ICurrentTenant _currentTenant;
    private readonly ITenantDomainStore _domains;

    public ShortLinkPublicUrlResolver(
        IOptions<AppUrlOptions> appUrls,
        IConfiguration configuration,
        ICurrentTenant currentTenant,
        ITenantDomainStore domains)
    {
        _appUrls = appUrls;
        _configuration = configuration;
        _currentTenant = currentTenant;
        _domains = domains;
    }

    public virtual async Task<string?> GetOriginAsync()
    {
        string? tenantHost = null;
        string? tenantSubdomain = null;
        if (_currentTenant.Id.HasValue)
        {
            tenantHost = await _domains.FindPrimaryHostAsync(_currentTenant.Id.Value);
            if (string.IsNullOrWhiteSpace(tenantHost))
            {
                var hosts = await _domains.ListPublicHostsAsync();
                tenantSubdomain = hosts.FirstOrDefault(host => host.TenantId == _currentTenant.Id)?.PrimarySubdomain;
            }
        }

        var publicRoot = _appUrls.Value.Applications[ShortLinkPublicUrl.PublicApplicationName]?.RootUrl;
        return ShortLinkPublicUrl.ResolveOrigin(
            publicRoot,
            _configuration["App:PublicHostUrl"],
            _configuration["OpenIddict:Applications:SufiPlatform_PublicHost:RootUrl"],
            tenantHost,
            tenantSubdomain);
    }

    public virtual async Task<string> GetAsync(string shortCode)
    {
        return ShortLinkPublicUrl.Build(await GetOriginAsync(), shortCode);
    }
}
