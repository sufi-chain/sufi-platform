using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(Volo.Abp.Domain.AbpDddDomainSharedModule))]
public class SufiFinancePaymentsDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpExceptionLocalizationOptions>(options =>
            options.MapCodeNamespace(SufiFinancePaymentsErrorCodes.Namespace, typeof(SufiFinanceResource)));
    }
}
