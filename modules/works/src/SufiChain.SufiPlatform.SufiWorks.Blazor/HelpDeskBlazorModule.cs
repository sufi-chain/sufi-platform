using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.Blazor.Menus;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.Menus.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks;

[DependsOn(
    typeof(HelpDeskApplicationContractsModule),
    typeof(HelpDeskKnowledgeBaseApplicationContractsModule),
    typeof(SufiMenusBlazorModule),
    typeof(SufiSettingsBlazorModule)
)]
public class HelpDeskBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new HelpDeskMenuContributor());
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(HelpDeskBlazorModule).Assembly);
        });

        Configure<SettingsComponentOptions>(options =>
        {
            options.Contributors.Add(new HelpDeskSettingsGroupContributor());
        });
    }
}