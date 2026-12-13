using Microsoft.Extensions.Configuration;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class PaymentPublicBaseUrlResolver : IPaymentPublicBaseUrlResolver, ITransientDependency
{
    private readonly ITenantDomainStore _tenantDomainStore;
    private readonly IConfiguration _configuration;

    public PaymentPublicBaseUrlResolver(
        ITenantDomainStore tenantDomainStore,
        IConfiguration configuration)
    {
        _tenantDomainStore = tenantDomainStore;
        _configuration = configuration;
    }

    public virtual async Task<string> ResolveAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId.HasValue)
        {
            var host = await _tenantDomainStore.FindPrimaryHostAsync(tenantId.Value);
            if (!host.IsNullOrWhiteSpace())
            {
                return PaymentCallbackUrls.ValidatePublicOrigin($"https://{host}");
            }
        }

        return PaymentCallbackUrls.RequireConfigHttpsBaseString(_configuration);
    }
}
