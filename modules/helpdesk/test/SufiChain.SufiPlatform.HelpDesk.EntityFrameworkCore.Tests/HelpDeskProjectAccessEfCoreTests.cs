using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Repositories;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk;

[DependsOn(
    typeof(HelpDeskProjectAccessGrantTestModule),
    typeof(HelpDeskEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqliteModule))]
public class HelpDeskProjectAccessSqliteModule : AbpModule
{
    private SqliteConnection _connection = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = "Data Source=:memory:";
            options.ConnectionStrings[SufiHelpDeskDbProperties.ConnectionStringName] = "Data Source=:memory:";
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(_connection)));
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        context.ServiceProvider.GetRequiredService<HelpDeskDbContext>()
            .GetService<IRelationalDatabaseCreator>()
            .CreateTables();
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context) => _connection.Dispose();
}

[DependsOn(typeof(HelpDeskProjectAccessSqliteModule))]
public class HelpDeskProjectAccessSqliteRaceModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        HelpDeskProjectAccessGrantLookupHiding.Register<EfCoreHelpDeskProjectAccessGrantRepository>(context.Services);
    }
}

public class EfCoreHelpDeskProjectAccessGrantTests
    : HelpDeskProjectAccessGrantPersistenceTests<HelpDeskProjectAccessSqliteModule>
{
}

public class EfCoreHelpDeskProjectAccessGrantRaceTests
    : HelpDeskProjectAccessGrantRaceTests<HelpDeskProjectAccessSqliteRaceModule>
{
}
