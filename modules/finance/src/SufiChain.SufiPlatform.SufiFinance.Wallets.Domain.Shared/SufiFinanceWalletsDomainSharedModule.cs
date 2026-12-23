using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(Volo.Abp.Domain.AbpDddDomainSharedModule))]
public class SufiFinanceWalletsDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpExceptionLocalizationOptions>(options =>
            options.MapCodeNamespace(SufiFinanceWalletsErrorCodes.Namespace, typeof(SufiFinanceResource)));
    }
}
