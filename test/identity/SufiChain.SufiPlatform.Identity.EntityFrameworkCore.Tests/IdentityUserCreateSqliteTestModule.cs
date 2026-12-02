using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Identity.Data;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.Identity;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpEntityFrameworkCoreSqliteModule),
    typeof(SufiIdentityApplicationModule),
    typeof(SufiIdentityEntityFrameworkCoreModule))]
public class IdentityUserCreateSqliteTestModule : AbpModule
{
    // Shared-cache memory database. One open connection keeps it alive for every context.
    private const string ConnectionString = "Data Source=identity-user-create-v300;Mode=Memory;Cache=Shared";

    private SqliteConnection _keepAlive = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        _keepAlive = new SqliteConnection(ConnectionString);
        _keepAlive.Open();

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = ConnectionString;
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(ConnectionString)));
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
        Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
        Configure<AbpBackgroundJobOptions>(options => options.IsJobExecutionEnabled = false);

        context.Services.AddAlwaysAllowAuthorization();

        // This contributor needs Hooshvare services that are outside this database.
        foreach (var descriptor in context.Services
                     .Where(service => service.ImplementationType == typeof(IdentityAdminAdvisorHooshvareDataSeedContributor))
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
