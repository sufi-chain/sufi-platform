using SufiChain.SufiPlatform.SufiFinance.Wallets.Blazor.Menus;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Wallets;
[DependsOn(typeof(SufiFinanceWalletsApplicationContractsModule), typeof(SufiFinanceBlazorModule))]
public class SufiFinanceWalletsBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
            options.MenuContributors.Add(new SufiFinanceWalletsMenuContributor()));
        Configure<SufiRouterOptions>(options =>
            options.AdditionalAssemblies.Add(typeof(SufiFinanceWalletsBlazorModule).Assembly));
    }
}
