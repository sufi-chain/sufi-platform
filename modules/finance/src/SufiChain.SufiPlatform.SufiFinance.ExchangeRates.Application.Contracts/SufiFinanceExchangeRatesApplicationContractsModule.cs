using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
[DependsOn(typeof(SufiFinanceExchangeRatesDomainSharedModule), typeof(SufiFinanceApplicationContractsModule), typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationContractsModule))]
public class SufiFinanceExchangeRatesApplicationContractsModule : AbpModule { }
