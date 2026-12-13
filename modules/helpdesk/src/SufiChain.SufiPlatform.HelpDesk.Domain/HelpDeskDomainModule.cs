using SufiChain.SufiPlatform.Core;
using SufiChain.SufiPlatform.Tags;
using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.HelpDesk;

[DependsOn(
    typeof(SufiTagsAbstractionsModule),
    typeof(HelpDeskDomainSharedModule),
    typeof(AbpDddDomainModule)
)]
public class HelpDeskDomainModule : AbpModule
{
}
