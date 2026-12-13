using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class HelpDeskBudgetEfModelTests
{
    [Fact]
    public void Budget_tables_keep_money_and_hours_at_decimal_19_4()
    {
        var options = new DbContextOptionsBuilder<TicketingDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        using var context = new TicketingDbContext(options);

        AssertMoney(context, typeof(ProjectBudget), nameof(ProjectBudget.MoneyAmount), "SufiHelpDesk.Ticketing.ProjectBudgets");
        AssertMoney(context, typeof(ProjectBudget), nameof(ProjectBudget.HourAmount), "SufiHelpDesk.Ticketing.ProjectBudgets");
        AssertMoney(context, typeof(RoleHourlyCostRate), nameof(RoleHourlyCostRate.HourlyAmount), "SufiHelpDesk.Ticketing.RoleHourlyCostRates");
        AssertMoney(context, typeof(PersonHourlyCostRate), nameof(PersonHourlyCostRate.HourlyAmount), "SufiHelpDesk.Ticketing.PersonHourlyCostRates");
        AssertMoney(context, typeof(BudgetManualCostLine), nameof(BudgetManualCostLine.Amount), "SufiHelpDesk.Ticketing.BudgetManualCostLines");

        var block = context.Model.FindEntityType(typeof(BudgetWorkLogBlockSetting));
        block.ShouldNotBeNull();
        block.GetTableName().ShouldBe("SufiHelpDesk.Ticketing.BudgetWorkLogBlocks");
        block.FindProperty(nameof(BudgetWorkLogBlockSetting.BoardId)).ShouldNotBeNull();

        var budget = context.Model.FindEntityType(typeof(ProjectBudget));
        var forecastFlag = budget!.FindProperty(nameof(ProjectBudget.ForecastOverNotified));
        forecastFlag.ShouldNotBeNull();
        forecastFlag.ClrType.ShouldBe(typeof(bool));
        forecastFlag.IsNullable.ShouldBeFalse();
    }

    private static void AssertMoney(TicketingDbContext context, Type entityType, string property, string table)
    {
        var entity = context.Model.FindEntityType(entityType);
        entity.ShouldNotBeNull();
        entity.GetTableName().ShouldBe(table);
        var column = entity.FindProperty(property);
        column.ShouldNotBeNull();
        column.GetPrecision().ShouldBe(19);
        column.GetScale().ShouldBe(4);
    }
}
