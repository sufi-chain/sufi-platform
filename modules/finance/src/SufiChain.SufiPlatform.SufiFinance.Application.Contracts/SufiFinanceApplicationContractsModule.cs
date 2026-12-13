using SufiChain.SufiPlatform.Authorization; using SufiChain.SufiPlatform.Ddd; using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance;
[DependsOn(typeof(SufiFinanceDomainSharedModule), typeof(SufiDddApplicationContractsModule), typeof(SufiAuthorizationModule))]
public class SufiFinanceApplicationContractsModule : AbpModule { }
