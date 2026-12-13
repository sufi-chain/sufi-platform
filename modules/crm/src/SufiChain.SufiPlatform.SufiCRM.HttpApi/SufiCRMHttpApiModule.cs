using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM;

[DependsOn(
    typeof(SufiCRMApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule)
)]
public class SufiCRMHttpApiModule : AbpModule
{
}
