using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Features;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCRM;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpFeaturesModule),
    typeof(AbpEntityFrameworkCoreSqliteModule),
    typeof(SufiCRMEntityFrameworkCoreModule),
    typeof(SufiCRMApplicationModule))]
public class CrmDealsSqliteTestModule : AbpModule
{
    private SqliteConnection _connection = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = "Data Source=:memory:";
            options.ConnectionStrings[SufiCRMDbProperties.ConnectionStringName] = "Data Source=:memory:";
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(_connection)));
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
        Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
        Configure<AbpBackgroundJobOptions>(options => options.IsJobExecutionEnabled = false);
        context.Services.AddTransient<CrmDealsTestFeatureValueProvider>();
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpFeatureOptions>(options =>
        {
            options.ValueProviders.RemoveAll(type => type == typeof(CrmDealsTestFeatureValueProvider));
            options.ValueProviders.Add(typeof(CrmDealsTestFeatureValueProvider));
        });
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _connection.Dispose();
    }
}

[DependsOn(typeof(CrmDealsSqliteTestModule))]
public class CrmDealsTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAlwaysAllowAuthorization();
    }
}

public class CrmDealsTestFeatureValueProvider : FeatureValueProvider
{
    public const string ProviderName = "CrmDealsTest";

    public CrmDealsTestFeatureValueProvider(IFeatureStore featureStore)
        : base(featureStore)
    {
    }

    public override string Name => ProviderName;

    public static bool DealsEnabled { get; set; }

    public override Task<string?> GetOrNullAsync(FeatureDefinition feature)
    {
        if (feature.Name == SufiCrmDealFeatures.Enable)
        {
            return Task.FromResult<string?>(DealsEnabled ? "true" : "false");
        }

        return Task.FromResult<string?>(null);
    }
}

public class CrmDealEventCollector :
    IDistributedEventHandler<DealCreatedEto>,
    IDistributedEventHandler<DealStageChangedEto>,
    ISingletonDependency
{
    public List<DealCreatedEto> Created { get; } = new();
    public List<DealStageChangedEto> StageChanged { get; } = new();

    public Task HandleEventAsync(DealCreatedEto eventData)
    {
        Created.Add(eventData);
        return Task.CompletedTask;
    }

    public Task HandleEventAsync(DealStageChangedEto eventData)
    {
        StageChanged.Add(eventData);
        return Task.CompletedTask;
    }
}
