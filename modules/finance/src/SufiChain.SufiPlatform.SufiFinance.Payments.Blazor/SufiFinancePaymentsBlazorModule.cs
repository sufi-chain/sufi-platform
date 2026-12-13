using SufiChain.SufiPlatform.SufiFinance.Payments.Blazor.Menus;
using SufiChain.SufiPlatform.SufiFinance.PaymentTransport;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Payments;
[DependsOn(
    typeof(SufiFinancePaymentsApplicationContractsModule),
    typeof(SufiFinancePaymentTransportBlazorModule),
    typeof(SufiFinanceBlazorModule))]
public class SufiFinancePaymentsBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
            options.MenuContributors.Add(new SufiFinancePaymentsMenuContributor()));
        Configure<SufiRouterOptions>(options =>
            options.AdditionalAssemblies.Add(typeof(SufiFinancePaymentsBlazorModule).Assembly));
    }
}
