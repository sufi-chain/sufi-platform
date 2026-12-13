using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[DependsOn(
    typeof(SufiFinancePaymentsDomainModule),
    typeof(SufiFinanceEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SufiFinancePaymentsEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SufiFinancePaymentsDbContext>(options =>
        {
            options.AddDefaultRepositories<ISufiFinancePaymentsDbContext>();
            options.AddRepository<PaymentRequest, EfCorePaymentRequestRepository>();
            options.AddRepository<GatewayConfig, EfCoreGatewayConfigRepository>();
            options.Entity<ZarinPalReconciliationRun>(entity =>
            {
                entity.DefaultWithDetailsFunc = query => query.Include(run => run.Items);
            });
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiFinancePaymentsDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });
        });
    }
}
