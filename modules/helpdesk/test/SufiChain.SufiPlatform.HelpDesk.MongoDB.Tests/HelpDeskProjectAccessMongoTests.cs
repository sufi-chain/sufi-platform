using Mongo2Go;
using MongoDB.Driver;
using SufiChain.SufiPlatform.HelpDesk.Repositories;
using Volo.Abp.Data;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk;

public static class HelpDeskProjectAccessMongoRunner
{
    private static readonly Lazy<MongoDbRunner> Runner = new(() =>
    {
        var runner = MongoDbRunner.Start();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => runner.Dispose();
        return runner;
    });

    public static string CreateConnectionString() =>
        new MongoUrlBuilder(Runner.Value.ConnectionString)
        {
            DatabaseName = "HelpDeskProjectAccess_" + Guid.NewGuid().ToString("N")
        }.ToString();
}

[DependsOn(
    typeof(HelpDeskProjectAccessGrantTestModule),
    typeof(HelpDeskMongoDbModule))]
public class HelpDeskProjectAccessMongoModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var connectionString = HelpDeskProjectAccessMongoRunner.CreateConnectionString();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connectionString;
            options.ConnectionStrings[SufiHelpDeskDbProperties.ConnectionStringName] = connectionString;
        });
    }
}

[DependsOn(typeof(HelpDeskProjectAccessMongoModule))]
public class HelpDeskProjectAccessMongoRaceModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        HelpDeskProjectAccessGrantLookupHiding.Register<MongoHelpDeskProjectAccessGrantRepository>(context.Services);
    }
}

public class MongoHelpDeskProjectAccessGrantTests
    : HelpDeskProjectAccessGrantPersistenceTests<HelpDeskProjectAccessMongoModule>
{
}

public class MongoHelpDeskProjectAccessGrantRaceTests
    : HelpDeskProjectAccessGrantRaceTests<HelpDeskProjectAccessMongoRaceModule>
{
}
