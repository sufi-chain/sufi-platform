using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Telegram;
using SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.Settings.EntityFrameworkCore;
using SufiChain.SufiPlatform.Features;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;

using Volo.Abp.EntityFrameworkCore.Sqlite;
namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(SufiComChatTestBaseModule),
    typeof(SufiComChatApplicationModule),
    typeof(SufiComChatEntityFrameworkCoreModule),
    typeof(SufiAIHooshvareEntityFrameworkCoreModule),
    typeof(SufiAIEntityFrameworkCoreModule),
    typeof(SufiComChannelsModule),
    typeof(SufiComChannelsTelegramModule),
    typeof(AbpEntityFrameworkCoreSqliteModule),
    typeof(SufiSettingsEntityFrameworkCoreModule),
    typeof(SufiFeaturesModule)
)]
public class SufiComChatApplicationTestModule : AbpModule
{
    private SqliteConnection? _sqliteConnection;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        _sqliteConnection = CreateDatabaseAndGetConnection();

        context.Services.Configure<AbpDbContextOptions>(options =>
        {
            options.Configure<SufiComChatDbContext>(configuration =>
            {
                configuration.DbContextOptions.UseSqlite(_sqliteConnection, contextOwnsConnection: false);
            });
            options.Configure<SettingsDbContext>(configuration =>
            {
                configuration.DbContextOptions.UseSqlite(_sqliteConnection, contextOwnsConnection: false);
            });
            options.Configure<AIHooshvareDbContext>(configuration =>
            {
                configuration.DbContextOptions.UseSqlite(_sqliteConnection, contextOwnsConnection: false);
            });
            options.Configure<AIDbContext>(configuration =>
            {
                configuration.DbContextOptions.UseSqlite(_sqliteConnection, contextOwnsConnection: false);
            });
        });

        // The chat and settings contexts share one in-memory SQLite connection, which cannot
        // hold two transactions or serve background workers concurrently.
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
        context.Services.Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
        context.Services.Configure<AbpBackgroundJobOptions>(options => options.IsJobExecutionEnabled = false);
        Configure<SettingsOptions>(options =>
        {
            options.SaveStaticSettingsToDatabase = false;
            options.IsDynamicSettingStoreEnabled = false;
        });

        ChatTestServiceConfiguration.ConfigureTestServices(context);

        // One open SQLite connection cannot serve the assistant turn queue, which
        // continues on a background thread after SendAsync returns.
        context.Services.Replace(ServiceDescriptor.Singleton<ChatAssistantTurnQueue, IdleChatAssistantTurnQueue>());
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _sqliteConnection?.Dispose();
    }

    private static SqliteConnection CreateDatabaseAndGetConnection()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<SufiComChatDbContext>()
            .UseSqlite(connection, contextOwnsConnection: false)
            .Options;

        using var dbContext = new SufiComChatDbContext(options);
        dbContext.GetService<IRelationalDatabaseCreator>().CreateTables();

        var settingsOptions = new DbContextOptionsBuilder<SettingsDbContext>()
            .UseSqlite(connection, contextOwnsConnection: false)
            .Options;

        using var settingsContext = new SettingsDbContext(settingsOptions);
        settingsContext.GetService<IRelationalDatabaseCreator>().CreateTables();

        var hooshvareOptions = new DbContextOptionsBuilder<AIHooshvareDbContext>()
            .UseSqlite(connection, contextOwnsConnection: false)
            .Options;

        using var hooshvareContext = new AIHooshvareDbContext(hooshvareOptions);
        hooshvareContext.GetService<IRelationalDatabaseCreator>().CreateTables();

        var aiOptions = new DbContextOptionsBuilder<AIDbContext>()
            .UseSqlite(connection, contextOwnsConnection: false)
            .Options;

        using var aiContext = new AIDbContext(aiOptions);
        aiContext.GetService<IRelationalDatabaseCreator>().CreateTables();

        return connection;
    }
}

/// <summary>
/// Drops assistant turns in the SQLite host so they do not lock the shared connection.
/// Queue behavior is covered by <c>ChatAssistantTurnQueueTests</c>, which builds its own queue.
/// </summary>
internal sealed class IdleChatAssistantTurnQueue : ChatAssistantTurnQueue
{
    public IdleChatAssistantTurnQueue(IServiceScopeFactory scopeFactory, ILogger<ChatAssistantTurnQueue> logger)
        : base(scopeFactory, logger)
    {
    }

    public override void Enqueue(ChatMessageSentEto eventData)
    {
    }
}
