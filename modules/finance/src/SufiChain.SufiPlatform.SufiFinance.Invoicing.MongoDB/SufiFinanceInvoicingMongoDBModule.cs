using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

[DependsOn(
    typeof(SufiFinanceInvoicingDomainModule),
    typeof(SufiFinanceMongoDBModule),
    typeof(AbpMongoDbModule)
)]
public class SufiFinanceInvoicingMongoDBModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<SufiFinanceInvoicingMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<Invoice, MongoInvoiceRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiFinanceInvoicingDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });
        });
    }
}
