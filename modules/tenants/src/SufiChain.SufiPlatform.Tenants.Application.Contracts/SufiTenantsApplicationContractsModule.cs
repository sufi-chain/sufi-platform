using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Tenants;

[DependsOn(
    typeof(SufiDddApplicationContractsModule),
    typeof(SufiTenantsDomainSharedModule)
)]
public class SufiTenantsApplicationContractsModule : AbpModule
{
}
