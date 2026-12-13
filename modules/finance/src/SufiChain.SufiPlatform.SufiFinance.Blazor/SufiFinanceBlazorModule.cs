using SufiChain.SufiPlatform.Menus.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiFinance.Blazor.Menus;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance;

[DependsOn(typeof(SufiFinanceApplicationContractsModule), typeof(SufiMenusBlazorModule), typeof(SufiSettingsBlazorModule))]
public class SufiFinanceBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(o => o.MenuContributors.Add(new SufiFinanceMenuContributor()));
        Configure<SufiRouterOptions>(o => o.AdditionalAssemblies.Add(typeof(SufiFinanceBlazorModule).Assembly));
        Configure<SettingsComponentOptions>(o => o.Contributors.Add(new FinanceSettingsGroupContributor()));
    }
}
