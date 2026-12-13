using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCMS
{
    [DependsOn(
        typeof(SufiCMSDomainSharedModule),
        typeof(SufiDddApplicationContractsModule),
        typeof(SufiAuthorizationModule))]
    public class SufiCMSApplicationContractsModule : AbpModule
    {
    }
}
