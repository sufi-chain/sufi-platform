using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM
{
    [DependsOn(typeof(SufiDddApplicationContractsModule))]
    public class SufiCRMApplicationContractsModule : AbpModule
    {
    }
}
