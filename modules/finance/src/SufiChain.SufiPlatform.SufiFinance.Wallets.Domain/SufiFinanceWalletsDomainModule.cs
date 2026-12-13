using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Wallets;
[DependsOn(typeof(SufiFinanceWalletsDomainSharedModule), typeof(SufiFinanceDomainModule), typeof(Volo.Abp.Domain.AbpDddDomainModule))]
public class SufiFinanceWalletsDomainModule : AbpModule { }
