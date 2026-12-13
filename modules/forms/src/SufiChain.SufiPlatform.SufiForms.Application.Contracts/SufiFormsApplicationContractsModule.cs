using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using SufiChain.SufiPlatform.Tags;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiForms;

[DependsOn(
    typeof(SufiFormsDomainSharedModule),
    typeof(SufiDddApplicationContractsModule),
    typeof(SufiAuthorizationModule),
    typeof(SufiTagsApplicationContractsModule))]
public class SufiFormsApplicationContractsModule : AbpModule
{
}
