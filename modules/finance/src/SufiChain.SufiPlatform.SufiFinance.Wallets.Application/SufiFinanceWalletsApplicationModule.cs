using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Wallets;
[DependsOn(
    typeof(SufiFinanceWalletsApplicationContractsModule),
    typeof(SufiFinanceWalletsDomainModule),
    typeof(SufiFinanceApplicationModule),
    typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule),
    typeof(AbpBackgroundWorkersModule))]
public class SufiFinanceWalletsApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiFinanceCurrencyLookupOptions>(options =>
            options.ReadPermissions.Add(SufiFinanceWalletsPermissions.Default));
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<ReservationExpiryWorker>();
    }
}
