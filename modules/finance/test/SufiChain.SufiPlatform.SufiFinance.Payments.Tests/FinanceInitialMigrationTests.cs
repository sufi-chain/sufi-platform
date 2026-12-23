using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class FinanceInitialMigrationTests
{
    [Fact]
    public void Generated_InitialFinance_creates_full_schema_with_callback_filter_and_fx()
    {
        var financeDir = FindFinanceMigrationsDirectory();
        var path = Directory.GetFiles(financeDir, "*_InitialFinance.cs")
            .First(p => !p.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase));
        var source = File.ReadAllText(path);

        Path.GetFileName(path).ShouldNotBe("20261013150000_InitialFinance.cs");
        File.Exists(Path.Combine(financeDir, "20261013150000_InitialFinance.cs")).ShouldBeFalse();
        source.ShouldContain("SufiFinance.Currencies");
        source.ShouldContain("SufiFinance.Payments.PaymentRequests");
        source.ShouldContain("OriginalCurrencyCode");
        source.ShouldContain("OriginalUnitPrice");
        source.ShouldContain("FxRate");
        source.ShouldContain("IX_SufiFinance_PaymentRequests_CallbackToken");
        source.ShouldContain("[CallbackToken] IS NOT NULL AND [IsDeleted] = 0");
        source.ShouldContain("[IsDeleted] = 0");
        source.ShouldContain("IX_SufiFinance.EventInboxReceipts_TenantId_Consumer_EventId");
        source.ShouldContain("IX_SufiFinance.Payments.TrackingNumberSequences_TenantId");
        source.ShouldContain("IX_SufiFinance.Wallets.WalletEntries_TenantId_IdempotencyKey");
        source.ShouldContain("IX_SufiFinance.Wallets.FundReservations_TenantId_IdempotencyKey");
        source.ShouldContain("filter: \"[TenantId] IS NOT NULL\");");
        source.ShouldNotContain("filter: \"[CallbackToken] IS NOT NULL\");");
        source.ShouldContain("SufiFinance.Payments.ReconciliationRuns");
        source.ShouldContain("SufiFinance.Payments.ReconciliationItems");
        source.ShouldContain("ProviderOnlyCount");
        source.ShouldContain("GatewayReference");
        source.ShouldContain("ProviderAmount");
        source.ShouldNotContain("ZarinPalReconciliation");
        source.ShouldNotContain("// Note: all tables below are created with the same pattern for brevity");
    }

    [Fact]
    public void Stub_InitialFinance_id_is_not_present_in_finance_migrations()
    {
        var financeDir = FindFinanceMigrationsDirectory();
        var ids = Directory.GetFiles(financeDir, "*_InitialFinance.cs")
            .Where(path => !path.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileNameWithoutExtension)
            .ToList();

        ids.ShouldContain(id => id!.Contains("InitialFinance", StringComparison.Ordinal));
        ids.ShouldNotContain("20261013150000_InitialFinance");
    }

    private static string FindFinanceMigrationsDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            foreach (var root in new[] { dir.FullName, Path.Combine(dir.FullName, "sufi-chain") })
            {
                var financeDir = Path.Combine(
                    root,
                    "hosts",
                    "SufiChane.SufiPlatform",
                    "src",
                    "SufiChane.SufiPlatform.EntityFrameworkCore",
                    "Migrations",
                    "Finance");
                if (Directory.Exists(financeDir))
                {
                    return financeDir;
                }
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("Finance migrations directory not found.");
    }
}
