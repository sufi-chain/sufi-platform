using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Payments.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[DependsOn(
    typeof(SufiFinancePaymentsDomainModule),
    typeof(SufiFinanceMongoDBModule),
    typeof(AbpMongoDbModule)
)]
public class SufiFinancePaymentsMongoDBModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<SufiFinancePaymentsMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<PaymentRequest, MongoPaymentRequestRepository>();
            options.AddRepository<GatewayConfig, MongoGatewayConfigRepository>();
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
