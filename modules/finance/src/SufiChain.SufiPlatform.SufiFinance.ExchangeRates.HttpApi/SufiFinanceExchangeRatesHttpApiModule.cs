using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
[DependsOn(typeof(SufiFinanceExchangeRatesApplicationContractsModule), typeof(SufiFinanceHttpApiModule))]
public class SufiFinanceExchangeRatesHttpApiModule : AbpModule { }
