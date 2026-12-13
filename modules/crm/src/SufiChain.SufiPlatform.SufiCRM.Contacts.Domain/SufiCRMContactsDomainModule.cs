using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(SufiCRMContactsDomainSharedModule)
)]
public class SufiCRMContactsDomainModule : AbpModule
{
}
