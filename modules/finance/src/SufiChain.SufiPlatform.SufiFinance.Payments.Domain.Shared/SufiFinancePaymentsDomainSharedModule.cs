using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Payments;
[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(Volo.Abp.Domain.AbpDddDomainSharedModule))]
public class SufiFinancePaymentsDomainSharedModule : AbpModule { }
