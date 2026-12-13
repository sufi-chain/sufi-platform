using Volo.Abp.Domain; using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance;
[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(AbpDddDomainModule))]
public class SufiFinanceDomainModule : AbpModule { }
