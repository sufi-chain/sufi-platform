using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare
{
    [DependsOn(
        typeof(SufiAIHooshvareDomainSharedModule),
        typeof(SufiDddApplicationContractsModule),
        typeof(SufiAuthorizationModule))]
    public class SufiAIHooshvareApplicationContractsModule : AbpModule
    {
    }
}
