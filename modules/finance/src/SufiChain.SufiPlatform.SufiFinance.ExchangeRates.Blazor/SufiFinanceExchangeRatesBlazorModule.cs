using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor.Menus;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
[DependsOn(typeof(SufiFinanceExchangeRatesApplicationContractsModule), typeof(SufiFinanceBlazorModule))]
public class SufiFinanceExchangeRatesBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
            options.MenuContributors.Add(new SufiFinanceExchangeRatesMenuContributor()));
        Configure<SufiRouterOptions>(options =>
            options.AdditionalAssemblies.Add(typeof(SufiFinanceExchangeRatesBlazorModule).Assembly));
    }
}
