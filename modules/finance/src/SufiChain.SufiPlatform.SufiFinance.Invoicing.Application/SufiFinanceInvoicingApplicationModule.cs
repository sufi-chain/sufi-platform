using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Permissions;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;
[DependsOn(
    typeof(SufiFinanceInvoicingApplicationContractsModule),
    typeof(SufiFinanceInvoicingDomainModule),
    typeof(SufiFinanceApplicationModule),
    typeof(SufiFinanceExchangeRatesApplicationContractsModule),
    typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule),
    typeof(AbpBackgroundWorkersModule))]
public class SufiFinanceInvoicingApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiFinanceCurrencyLookupOptions>(options =>
            options.ReadPermissions.Add(SufiFinanceInvoicingPermissions.Default));
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<InvoiceExpiryWorker>();
    }
}
