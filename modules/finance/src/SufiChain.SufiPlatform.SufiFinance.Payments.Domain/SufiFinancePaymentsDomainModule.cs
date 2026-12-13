using SufiChain.SufiPlatform.SufiCom;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[DependsOn(
    typeof(SufiFinancePaymentsDomainSharedModule),
    typeof(SufiFinanceDomainModule),
    typeof(Volo.Abp.Domain.AbpDddDomainModule),
    typeof(SufiComHmacModule))]
public class SufiFinancePaymentsDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiPaymentProviderOptions>(_ => { });
    }
}
