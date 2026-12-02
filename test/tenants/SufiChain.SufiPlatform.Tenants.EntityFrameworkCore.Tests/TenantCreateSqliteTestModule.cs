using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Caching;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using SufiChain.SufiPlatform.Tenants.Data;
using SufiChain.SufiPlatform.Tenants.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.Tenants;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpEntityFrameworkCoreSqliteModule),
    typeof(SufiTenantsApplicationModule),
    typeof(SufiTenantsEntityFrameworkCoreModule),
    typeof(SufiIdentityEntityFrameworkCoreModule))]
public class TenantCreateSqliteTestModule : AbpModule
{
    // Shared-cache memory database. One open connection keeps it alive for every context.
    private const string ConnectionString = "Data Source=tenant-create-v280;Mode=Memory;Cache=Shared";

    private SqliteConnection _keepAlive = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        _keepAlive = new SqliteConnection(ConnectionString);
        _keepAlive.Open();

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = ConnectionString;
            options.ConnectionStrings[SufiTenantsDbProperties.ConnectionStringName] = ConnectionString;
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(ConnectionString)));
        // Two contexts share this database. A cross-context SQLite transaction locks the file.
        // SaveChanges still checks concurrency stamps.
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);

        context.Services.AddAlwaysAllowAuthorization();
        context.Services.AddSingleton<ICacheRevocationStore, CacheRevocationStore>();

        // Host New Tenant calls IDataSeeder. This contributor needs Hooshvare services
        // that are outside the tenant and identity databases under test.
        foreach (var descriptor in context.Services
                     .Where(service => service.ImplementationType == typeof(TenantsDiagnosticsHooshvareDataSeedContributor))
                     .ToList())
        {
            context.Services.Remove(descriptor);
        }
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _keepAlive.Dispose();
    }
}
