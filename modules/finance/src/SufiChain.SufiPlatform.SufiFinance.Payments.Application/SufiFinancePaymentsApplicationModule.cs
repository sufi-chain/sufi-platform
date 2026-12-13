using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[DependsOn(
    typeof(SufiFinancePaymentsApplicationContractsModule),
    typeof(SufiFinancePaymentsDomainModule),
    typeof(SufiFinanceApplicationModule),
    typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule),
    typeof(AbpBackgroundWorkersModule))]
public class SufiFinancePaymentsApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiFinanceCurrencyLookupOptions>(options =>
            options.ReadPermissions.Add(SufiFinancePaymentsPermissions.Default));
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<PaymentExpiryWorker>();
        await context.AddBackgroundWorkerAsync<PaymentVerifyRetryWorker>();
        await context.AddBackgroundWorkerAsync<ZarinPalUnverifiedInquiryWorker>();
        await context.AddBackgroundWorkerAsync<ZarinPalReconciliationWorker>();
        await context.AddBackgroundWorkerAsync<GatewayHealthWorker>();
    }
}
