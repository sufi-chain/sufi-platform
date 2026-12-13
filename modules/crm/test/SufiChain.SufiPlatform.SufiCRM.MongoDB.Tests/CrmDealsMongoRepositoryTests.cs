using Mongo2Go;
using MongoDB.Driver;
using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.MongoDB;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM;

public class CrmDealsMongoRepositoryTests : AbpIntegratedTest<CrmDealsMongoTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    [Fact]
    public async Task Repositories_round_trip_deals_and_hide_them_from_another_tenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var linkId = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var pipelineId = Guid.NewGuid();
        var stageId = Guid.NewGuid();
        var otherStageId = Guid.NewGuid();
        var dealId = Guid.NewGuid();
        var activityId = Guid.NewGuid();

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(tenantA))
            {
                var company = new Company(companyId, tenantA, "Mongo Co", email: "mongo@example.com");
                await GetRequiredService<IRepository<Company, Guid>>().InsertAsync(company, autoSave: true);
                await GetRequiredService<IRepository<ContactCompanyLink, Guid>>().InsertAsync(
                    new ContactCompanyLink(linkId, tenantA, contactId, companyId, "Buyer"),
                    autoSave: true);
                await GetRequiredService<IRepository<Pipeline, Guid>>().InsertAsync(
                    new Pipeline(pipelineId, tenantA, "Mongo pipeline", isDefault: true),
                    autoSave: true);
                await GetRequiredService<IRepository<Stage, Guid>>().InsertAsync(
                    new Stage(stageId, tenantA, pipelineId, "New", 0),
                    autoSave: true);
                await GetRequiredService<IRepository<Stage, Guid>>().InsertAsync(
                    new Stage(otherStageId, tenantA, pipelineId, "Won", 1),
                    autoSave: true);
                var deal = new Deal(dealId, tenantA, "Mongo deal", pipelineId, stageId, companyId, contactId, 12m, "IRR");
                await GetRequiredService<IRepository<Deal, Guid>>().InsertAsync(deal, autoSave: true);
                await GetRequiredService<IRepository<Activity, Guid>>().InsertAsync(
                    new Activity(activityId, tenantA, "Called", ActivityType.Call, new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc), dealId, contactId, companyId, "Spoke"),
                    autoSave: true);

                (await GetRequiredService<IRepository<Company, Guid>>().GetAsync(companyId)).Name.ShouldBe("Mongo Co");
                (await GetRequiredService<IRepository<Deal, Guid>>().GetAsync(dealId)).StageId.ShouldBe(stageId);
                (await GetRequiredService<IRepository<Activity, Guid>>().GetAsync(activityId)).Subject.ShouldBe("Called");
                (await GetRequiredService<IRepository<ContactCompanyLink, Guid>>().GetAsync(linkId)).JobTitle.ShouldBe("Buyer");
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(tenantB))
            {
                (await GetRequiredService<IRepository<Company, Guid>>().GetCountAsync()).ShouldBe(0);
                (await GetRequiredService<IRepository<Deal, Guid>>().GetCountAsync()).ShouldBe(0);
                (await GetRequiredService<IRepository<Activity, Guid>>().GetCountAsync()).ShouldBe(0);
                (await GetRequiredService<IRepository<Pipeline, Guid>>().GetCountAsync()).ShouldBe(0);
                (await GetRequiredService<IRepository<ContactCompanyLink, Guid>>().GetCountAsync()).ShouldBe(0);
                await Should.ThrowAsync<EntityNotFoundException>(() => GetRequiredService<IRepository<Company, Guid>>().GetAsync(companyId));
                await Should.ThrowAsync<EntityNotFoundException>(() => GetRequiredService<IRepository<Deal, Guid>>().GetAsync(dealId));
                await Should.ThrowAsync<EntityNotFoundException>(() => GetRequiredService<IRepository<Activity, Guid>>().GetAsync(activityId));
                await GetRequiredService<IRepository<Deal, Guid>>().DeleteAsync(dealId, autoSave: true);
                await GetRequiredService<IRepository<Activity, Guid>>().DeleteAsync(activityId, autoSave: true);
                await GetRequiredService<IRepository<Company, Guid>>().DeleteAsync(companyId, autoSave: true);
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(tenantA))
            {
                var deals = GetRequiredService<IRepository<Deal, Guid>>();
                var deal = await deals.GetAsync(dealId);
                deal.Title.ShouldBe("Mongo deal");
                deal.MoveTo(pipelineId, otherStageId);
                await deals.UpdateAsync(deal, autoSave: true);
                (await deals.GetAsync(dealId)).StageId.ShouldBe(otherStageId);
                (await GetRequiredService<IRepository<Activity, Guid>>().GetAsync(activityId)).Body.ShouldBe("Spoke");
            }
        });
    }

    private async Task WithUnitOfWorkAsync(Func<Task> action)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        await action();
        await uow.CompleteAsync();
    }
}

public static class CrmDealsMongoRunner
{
    private static readonly Lazy<MongoDbRunner> Runner = new(() =>
    {
        var runner = MongoDbRunner.Start();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => runner.Dispose();
        return runner;
    });

    public static string CreateDatabaseConnectionString() =>
        new MongoUrlBuilder(Runner.Value.ConnectionString)
        {
            DatabaseName = $"CrmDeals_{Guid.NewGuid():N}"
        }.ToString();
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(SufiCRMMongoDbModule))]
public class CrmDealsMongoTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var connectionString = CrmDealsMongoRunner.CreateDatabaseConnectionString();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connectionString;
            options.ConnectionStrings[SufiCRMDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[SufiCRMContactsDbProperties.ConnectionStringName] = connectionString;
        });
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
        Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
    }
}
