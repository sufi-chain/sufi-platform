using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Wallets;
[DependsOn(typeof(SufiFinanceWalletsDomainSharedModule), typeof(SufiFinanceApplicationContractsModule), typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationContractsModule))]
public class SufiFinanceWalletsApplicationContractsModule : AbpModule { }
