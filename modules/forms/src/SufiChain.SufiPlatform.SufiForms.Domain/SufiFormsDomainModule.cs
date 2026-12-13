using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiForms;

[DependsOn(
    typeof(SufiFormsDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class SufiFormsDomainModule : AbpModule
{
}
