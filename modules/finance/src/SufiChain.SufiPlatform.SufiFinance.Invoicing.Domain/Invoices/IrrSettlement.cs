using SufiChain.SufiPlatform.SufiFinance.Currencies;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

/// <summary>
/// Interim IRR rounding until sufi-chain#204 confirms the accountant rule.
/// The payable unit price is the original unit price times the rate, ceiled to a whole rial.
/// The line total is that unit price times the quantity. A later rate does not rewrite a frozen line.
/// </summary>
public static class IrrSettlement
{
    public static bool Applies(string? currencyCode) =>
        string.Equals(
            currencyCode?.Trim(),
            SufiFinanceCurrencyCodes.Irr,
            StringComparison.OrdinalIgnoreCase);

    public static decimal RoundUnitPrice(decimal originalUnitPrice, decimal rate) =>
        decimal.Ceiling(originalUnitPrice * rate);
}
