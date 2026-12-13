using SufiChain.SufiPlatform.SufiCRM.Contacts;
using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.SufiCRM;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(SufiCRMContactsDomainSharedModule)
)]
public class SufiCRMDomainModule : AbpModule
{
}
