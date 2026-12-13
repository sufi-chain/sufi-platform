using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Payments;
[DependsOn(typeof(SufiFinancePaymentsApplicationContractsModule), typeof(SufiFinanceHttpApiModule))]
public class SufiFinancePaymentsHttpApiModule : AbpModule { }
