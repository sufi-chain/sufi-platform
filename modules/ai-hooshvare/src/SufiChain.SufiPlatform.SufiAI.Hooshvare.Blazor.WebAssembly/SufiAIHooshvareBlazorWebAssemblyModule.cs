using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor;

[DependsOn(
    typeof(SufiAIHooshvareBlazorModule),
    typeof(SufiAIHooshvareHttpApiClientModule))]
public class SufiAIHooshvareBlazorWebAssemblyModule : AbpModule
{
}
