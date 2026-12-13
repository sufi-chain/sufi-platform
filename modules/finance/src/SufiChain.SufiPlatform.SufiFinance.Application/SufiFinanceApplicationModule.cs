using SufiChain.SufiPlatform.Ddd;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance;

[DependsOn(
    typeof(SufiFinanceApplicationContractsModule),
    typeof(SufiFinanceDomainModule),
    typeof(SufiDddApplicationModule),
    typeof(SufiEventBusAbstractionsModule))]
public class SufiFinanceApplicationModule : AbpModule
{
}
