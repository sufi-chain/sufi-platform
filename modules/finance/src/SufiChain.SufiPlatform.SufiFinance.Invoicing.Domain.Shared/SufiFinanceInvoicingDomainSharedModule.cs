using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(Volo.Abp.Domain.AbpDddDomainSharedModule))]
public class SufiFinanceInvoicingDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpExceptionLocalizationOptions>(options =>
            options.MapCodeNamespace(SufiFinanceInvoicingErrorCodes.Namespace, typeof(SufiFinanceResource)));
    }
}
