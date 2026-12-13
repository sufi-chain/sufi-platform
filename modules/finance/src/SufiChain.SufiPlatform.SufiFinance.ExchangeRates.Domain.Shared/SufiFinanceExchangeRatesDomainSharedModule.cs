using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(Volo.Abp.Domain.AbpDddDomainSharedModule))]
public class SufiFinanceExchangeRatesDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // The code namespace is SufiFinance.ExchangeRates, which is not covered by the SufiFinance mapping.
        Configure<AbpExceptionLocalizationOptions>(options =>
            options.MapCodeNamespace(SufiFinanceExchangeRatesErrorCodes.Namespace, typeof(SufiFinanceResource)));
    }
}
