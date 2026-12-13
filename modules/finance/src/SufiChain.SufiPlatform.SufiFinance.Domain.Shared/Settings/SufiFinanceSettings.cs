namespace SufiChain.SufiPlatform.SufiFinance.Settings;
public static class SufiFinanceSettings
{
    public const string DefaultCurrencyCode = "SufiFinance.DefaultCurrencyCode";
    public const string DisplayCurrencyCode = "SufiFinance.DisplayCurrencyCode";
    public const string VatEnabled = "SufiFinance.VatEnabled";
    public const string VatPercent = "SufiFinance.VatPercent";

    /// <summary>
    /// Portal and admin invoice print page. Off until an administrator turns it on.
    /// The page reads the VAT stored on the invoice.
    /// </summary>
    public const string InvoicePrintEnabled = "SufiFinance.Invoices.Print.Enabled";

    /// <summary>
    /// How far the purchased AI Credit balance may go below zero, in credits.
    /// The default value is defined only on the setting definition.
    /// </summary>
    public const string AiCreditNegativeGrace = "SufiFinance.AiCredit.NegativeGrace";

    /// <summary>
    /// Host manual USD→IRR rate (rial per one US dollar). Empty until an administrator sets it.
    /// sufi-chain#408. The SufiFinance.AiCredits feature stays off until an administrator enables it.
    /// </summary>
    public const string UsdToIrrRate = "SufiFinance.AiCredit.UsdToIrrRate";

    /// <summary>
    /// UTC timestamp of the last host save of <see cref="UsdToIrrRate"/>, round-trip ISO-8601.
    /// Empty while the rate is unset.
    /// </summary>
    public const string UsdToIrrRateUpdatedAt = "SufiFinance.AiCredit.UsdToIrrRateUpdatedAt";

    /// <summary>
    /// What to do when a gateway payment completes after the invoice is cancelled or expired.
    /// Default <see cref="OrphanedPaymentDispositions.None"/> leaves the historical silent return in place.
    /// </summary>
    public const string OrphanedPaymentDisposition = "SufiFinance.Payments.OrphanedPaymentDisposition";
}

public static class OrphanedPaymentDispositions
{
    public const string None = "None";
    public const string WalletCredit = "WalletCredit";
    public const string RefundDue = "RefundDue";

    public static bool IsWalletCredit(string? value) =>
        string.Equals(value, WalletCredit, StringComparison.OrdinalIgnoreCase);

    public static bool IsRefundDue(string? value) =>
        string.Equals(value, RefundDue, StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            string.Equals(value, None, StringComparison.OrdinalIgnoreCase))
        {
            return None;
        }

        if (IsWalletCredit(value))
        {
            return WalletCredit;
        }

        if (IsRefundDue(value))
        {
            return RefundDue;
        }

        return None;
    }

    public static bool IsKnown(string? value)
    {
        var normalized = Normalize(value);
        return normalized is None or WalletCredit or RefundDue;
    }
}
