using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[DependsOn(
    typeof(SufiCRMContactsApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule)
)]
public class SufiCRMContactsHttpApiModule : AbpModule
{
}
