using System.IO;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class PaymentReconciliationMenuTests
{
    [Fact]
    public void Menu_contributor_shows_reconciliation_without_the_recovery_setting()
    {
        var menu = File.ReadAllText(FindRepoFile(
            "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Payments.Blazor/Menus/SufiFinancePaymentsMenuContributor.cs"));

        menu.ShouldContain("SufiFinance.Payments.Reconciliation");
        menu.ShouldContain("/panel/admin/finance/payments/reconciliation");
        menu.ShouldNotContain("ZarinPalRecoverySettings.Enabled");
        menu.ShouldNotContain("zarinpal-reconciliation");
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
