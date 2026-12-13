using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;
[DependsOn(typeof(SufiFinanceInvoicingDomainSharedModule), typeof(SufiFinanceDomainModule), typeof(Volo.Abp.Domain.AbpDddDomainModule))]
public class SufiFinanceInvoicingDomainModule : AbpModule { }
