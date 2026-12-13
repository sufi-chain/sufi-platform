using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;
[DependsOn(typeof(SufiFinanceInvoicingDomainSharedModule), typeof(SufiFinanceApplicationContractsModule), typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationContractsModule))]
public class SufiFinanceInvoicingApplicationContractsModule : AbpModule { }
