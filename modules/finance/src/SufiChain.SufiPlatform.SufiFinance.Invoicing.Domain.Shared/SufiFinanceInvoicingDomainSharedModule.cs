using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;
[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(Volo.Abp.Domain.AbpDddDomainSharedModule))]
public class SufiFinanceInvoicingDomainSharedModule : AbpModule { }
