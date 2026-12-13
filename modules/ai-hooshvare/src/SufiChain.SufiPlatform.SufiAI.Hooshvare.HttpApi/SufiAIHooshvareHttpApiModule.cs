using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

[DependsOn(
    typeof(SufiAIHooshvareApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule))]
public class SufiAIHooshvareHttpApiModule : AbpModule
{
}
