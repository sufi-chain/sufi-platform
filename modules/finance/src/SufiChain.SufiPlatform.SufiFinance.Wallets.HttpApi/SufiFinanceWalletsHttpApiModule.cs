using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Wallets;
[DependsOn(typeof(SufiFinanceWalletsApplicationContractsModule), typeof(SufiFinanceHttpApiModule))]
public class SufiFinanceWalletsHttpApiModule : AbpModule { }
