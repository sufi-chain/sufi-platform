using System.Data;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(HelpDeskTicketingEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqliteModule))]
public class TicketWorkflowStatusBackfillSqliteModule : AbpModule
{
    private readonly SqliteConnection _keepAlive;
    private readonly string _connectionString;

    public TicketWorkflowStatusBackfillSqliteModule()
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = "helpdesk-backfill-" + Guid.NewGuid().ToString("N"),
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared
        }.ToString();
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = _connectionString;
            options.ConnectionStrings[SufiHelpDeskDbProperties.ConnectionStringName] = _connectionString;
            options.ConnectionStrings[HelpDeskTicketingDbProperties.ConnectionStringName] = _connectionString;
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(_connectionString)));
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var database = context.ServiceProvider.GetRequiredService<TicketingDbContext>();
        var script = database.Database.GenerateCreateScript()
            .Replace("[", "\"", StringComparison.Ordinal)
            .Replace("]", "\"", StringComparison.Ordinal);
        var connection = database.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }

        foreach (var statement in Split(script))
        {
            using var command = connection.CreateCommand();
            command.CommandText = statement;
            command.ExecuteNonQuery();
        }
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context) => _keepAlive.Dispose();

    private static IEnumerable<string> Split(string script)
    {
        var builder = new StringBuilder();
        foreach (var line in script.Split('\n'))
        {
            builder.AppendLine(line);
            if (line.TrimEnd().EndsWith(';'))
            {
                yield return builder.ToString();
                builder.Clear();
            }
        }

        if (builder.Length > 0)
        {
            yield return builder.ToString();
        }
    }
}

public class EfCoreTicketWorkflowStatusBackfillTests
    : TicketWorkflowStatusBackfillPersistenceTests<TicketWorkflowStatusBackfillSqliteModule>
{
}

public class EfCoreTicketBoardTests
    : TicketBoardPersistenceTests<TicketWorkflowStatusBackfillSqliteModule>
{
}
