using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;
[DependsOn(typeof(SufiFinanceInvoicingApplicationContractsModule), typeof(SufiFinanceHttpApiModule))]
public class SufiFinanceInvoicingHttpApiModule : AbpModule { }
