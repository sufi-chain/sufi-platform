using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Menus;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Menus;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Settings;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor;

[DependsOn(
    typeof(SufiAIApplicationContractsModule),
    typeof(SufiAIHooshvareApplicationModule),
    typeof(SufiAIHooshvareBlazorPublicModule),
    typeof(SufiAIHooshvareApplicationContractsModule),
    typeof(SufiSettingsBlazorModule))]
public class SufiAIHooshvareBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new AIHooshvareMenuContributor());
            options.MenuContributors.Add(new ChatAgentMenuContributor());
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(SufiAIHooshvareBlazorModule).Assembly);
        });

        Configure<SettingsComponentOptions>(options =>
        {
            options.Contributors.Add(new HooshvareSettingsGroupContributor());
        });

        Configure<DynamicLayoutComponentOptions>(options =>
        {
            options.Add<HooshvareGlobalLauncher>();
        });
    }
}
