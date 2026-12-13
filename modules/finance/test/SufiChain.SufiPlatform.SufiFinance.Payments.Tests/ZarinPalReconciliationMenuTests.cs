using System.IO;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class ZarinPalReconciliationMenuTests
{
    [Fact]
    public void Menu_contributor_gates_reconciliation_on_the_recovery_setting()
    {
        var menu = File.ReadAllText(FindRepoFile(
            "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Payments.Blazor/Menus/SufiFinancePaymentsMenuContributor.cs"));

        menu.ShouldContain("ZarinPalRecoverySettings.Enabled");
        menu.ShouldContain("IsTrueAsync");
        menu.ShouldContain("SufiFinance.Payments.ZarinPalReconciliation");

        var enabledGate = menu.IndexOf("IsTrueAsync(ZarinPalRecoverySettings.Enabled)", StringComparison.Ordinal);
        var menuItem = menu.IndexOf("SufiFinance.Payments.ZarinPalReconciliation", StringComparison.Ordinal);
        enabledGate.ShouldBeGreaterThan(-1);
        menuItem.ShouldBeGreaterThan(enabledGate);
    }

    private static string FindRepoFile(string relativePath)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(relativePath);
    }
}
