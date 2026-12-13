using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

[DependsOn(
    typeof(SufiFinanceInvoicingDomainModule),
    typeof(SufiFinanceEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SufiFinanceInvoicingEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SufiFinanceInvoicingDbContext>(options =>
        {
            options.AddDefaultRepositories<ISufiFinanceInvoicingDbContext>();
            options.AddRepository<Invoice, EfCoreInvoiceRepository>();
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
