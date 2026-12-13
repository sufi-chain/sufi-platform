using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

[DependsOn(
    typeof(SufiAIHooshvareDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class SufiAIHooshvareDomainModule : AbpModule
{
}
