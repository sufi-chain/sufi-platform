using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

public class MoneyAmountEntryTests
{
    [Fact]
    public void Deposit_Pay_ConfirmsFormattedAmount()
    {
        var code = Read("SufiChain.SufiPlatform.SufiFinance.Payments.Blazor", "Pages", "Deposit.razor.cs");
        code.ShouldContain("Payments:ConfirmAmount");
        code.ShouldContain("Amount = _amount");
        code.ShouldContain("#,0.################");
    }

    [Fact]
    public void Deposit_Pay_SendsTypedAmount()
    {
        var razor = Read("SufiChain.SufiPlatform.SufiFinance.Payments.Blazor", "Pages", "Deposit.razor");
        razor.ShouldContain("@bind-Value=\"_amount\"");
        var code = Read("SufiChain.SufiPlatform.SufiFinance.Payments.Blazor", "Pages", "Deposit.razor.cs");
        var confirmAt = code.IndexOf("Payments:ConfirmAmount", StringComparison.Ordinal);
        var createAt = code.IndexOf("CreateAsync", confirmAt, StringComparison.Ordinal);
        confirmAt.ShouldBeGreaterThan(0);
        createAt.ShouldBeGreaterThan(confirmAt);
    }

    [Fact]
    public void InvoiceEditor_UnitPrice_UsesKeyedLines()
    {
        var razor = Read("SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor", "Pages", "Admin", "InvoiceEditor.razor");
        razor.ShouldContain("@key=\"line\"");
        razor.ShouldContain("@bind-Value=\"line.UnitPrice\"");
        razor.ShouldContain("@bind-Value=\"line.Quantity\"");
    }

    private static string Read(string project, params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[] { dir.FullName, "modules", "finance", "src", project }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
