using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

[DependsOn(
    typeof(HelpDeskProjectAccessGrantTestModule),
    typeof(HelpDeskTicketingMongoDbModule))]
public class HelpDeskBudgetMongoModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var connectionString = HelpDeskProjectAccessMongoRunner.CreateConnectionString();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connectionString;
            options.ConnectionStrings[SufiHelpDeskDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[HelpDeskTicketingDbProperties.ConnectionStringName] = connectionString;
        });
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
    }
}

public class HelpDeskBudgetMongoTests : HelpDeskProjectAccessGrantTestBase<HelpDeskBudgetMongoModule>
{
    [Fact]
    public async Task Budget_rate_and_manual_cost_round_trip()
    {
        var projectId = Guid.NewGuid();
        var epicId = Guid.NewGuid();
        var budgets = GetRequiredService<IRepository<ProjectBudget, Guid>>();
        var rates = GetRequiredService<IRepository<PersonHourlyCostRate, Guid>>();
        var lines = GetRequiredService<IRepository<BudgetManualCostLine, Guid>>();
        var budget = new ProjectBudget(
            Guid.NewGuid(),
            null,
            projectId,
            epicId,
            250m,
            HelpDeskBudgetCurrency.Irr,
            12.5m,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc));
        budget.MarkForecastOverNotified();
        var rate = new PersonHourlyCostRate(
            Guid.NewGuid(),
            null,
            projectId,
            Guid.NewGuid(),
            18.75m,
            HelpDeskBudgetCurrency.Usd,
            null,
            null);
        var line = new BudgetManualCostLine(
            Guid.NewGuid(),
            null,
            projectId,
            epicId,
            new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc),
            40m,
            HelpDeskBudgetCurrency.Irr,
            "Taxi");

        await InUnit(async () =>
        {
            await budgets.InsertAsync(budget, autoSave: true);
            await rates.InsertAsync(rate, autoSave: true);
            await lines.InsertAsync(line, autoSave: true);
        });

        await InUnit(async () =>
        {
            var stored = await budgets.GetAsync(budget.Id);
            stored.EpicTicketId.ShouldBe(epicId);
            stored.MoneyAmount.ShouldBe(250m);
            stored.HourAmount.ShouldBe(12.5m);
            stored.Currency.ShouldBe(HelpDeskBudgetCurrency.Irr);
            stored.ForecastOverNotified.ShouldBeTrue();
            stored.OverBudgetNotified.ShouldBeFalse();
            (await rates.GetAsync(rate.Id)).Currency.ShouldBe(HelpDeskBudgetCurrency.Usd);
            (await lines.GetAsync(line.Id)).Description.ShouldBe("Taxi");
        });
    }
}
