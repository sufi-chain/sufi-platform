using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor.Menus;
using SufiChain.SufiPlatform.SufiFinance.PaymentTransport;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;
[DependsOn(
    typeof(SufiFinanceInvoicingApplicationContractsModule),
    typeof(SufiFinancePaymentTransportBlazorModule),
    typeof(SufiFinanceBlazorModule))]
public class SufiFinanceInvoicingBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
            options.MenuContributors.Add(new SufiFinanceInvoicingMenuContributor()));
        Configure<SufiRouterOptions>(options =>
            options.AdditionalAssemblies.Add(typeof(SufiFinanceInvoicingBlazorModule).Assembly));
        context.Services.AddScoped<InvoiceEditorSkipLoad>();
    }
}
