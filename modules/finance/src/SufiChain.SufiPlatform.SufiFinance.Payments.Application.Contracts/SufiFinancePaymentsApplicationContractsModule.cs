using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Payments;
[DependsOn(typeof(SufiFinancePaymentsDomainSharedModule), typeof(SufiFinanceApplicationContractsModule), typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationContractsModule))]
public class SufiFinancePaymentsApplicationContractsModule : AbpModule { }
