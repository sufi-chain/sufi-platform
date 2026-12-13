using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.Calendar;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Calendar.Hooshvare;

[DependsOn(
    typeof(SufiCalendarAssistantModule),
    typeof(SufiCalendarAIModule),
    typeof(SufiCalendarDomainSharedModule),
    typeof(SufiAIHooshvareApplicationModule),
    typeof(SufiDddApplicationModule))]
public class CalendarHooshvareApplicationModule : AbpModule
{
}
