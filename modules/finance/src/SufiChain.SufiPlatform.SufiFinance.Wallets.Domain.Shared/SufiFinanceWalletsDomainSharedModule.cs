using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Wallets;
[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(Volo.Abp.Domain.AbpDddDomainSharedModule))]
public class SufiFinanceWalletsDomainSharedModule : AbpModule { }
