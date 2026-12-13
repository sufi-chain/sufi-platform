using SufiChain.SufiPlatform.Ddd;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Calendar;

[DependsOn(
    typeof(SufiCalendarAIModule),
    typeof(SufiCalendarDomainSharedModule),
    typeof(SufiAIHooshvareApplicationModule),
    typeof(SufiDddApplicationModule))]
public class SufiCalendarAssistantModule : AbpModule
{
}
