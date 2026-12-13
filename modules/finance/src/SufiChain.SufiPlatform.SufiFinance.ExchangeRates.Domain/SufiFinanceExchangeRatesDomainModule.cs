using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
[DependsOn(typeof(SufiFinanceExchangeRatesDomainSharedModule), typeof(SufiFinanceDomainModule), typeof(Volo.Abp.Domain.AbpDddDomainModule))]
public class SufiFinanceExchangeRatesDomainModule : AbpModule { }
