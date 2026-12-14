using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;
using SufiChain.SufiPlatform.Calendar.Blazor.Public;
using SufiChain.SufiPlatform.Calendar.Assistant.Blazor.Menus;
using SufiChain.SufiPlatform.UI.Bundling;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Calendar.Assistant.Blazor;

[DependsOn(
    typeof(SufiCalendarBlazorPublicModule),
    typeof(SufiAIHooshvareBlazorPublicModule)
)]
public class SufiCalendarAssistantBlazorModule : AbpModule
{
    public const string StylePath = "/_content/SufiChain.SufiPlatform.Calendar.Assistant.Blazor/calendar-assistant.css";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<BundleOptions>(options =>
        {
            options.StyleBundles.Add(CalendarPublicBundles.Styles.Global, StylePath);
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(SufiCalendarAssistantBlazorModule).Assembly);
        });
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
        {
            if (options.MenuContributors.Any(contributor => contributor is CalendarAssistantMenuContributor))
            {
                return;
            }

            options.MenuContributors.Add(new CalendarAssistantMenuContributor());
        });
    }
}
