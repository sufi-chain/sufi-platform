namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

/// <summary>
/// AI Credit (AIC). One credit is pegged to one US dollar.
/// Amounts use two decimal places and round half away from zero.
/// A credit is a non-refundable usage allowance. It is not cash.
/// </summary>
public static class AiCreditUnit
{
    public const string CurrencyCode = SufiFinanceCurrencyCodes.Aic;

    public const string PegCurrencyCode = SufiFinanceCurrencyCodes.Usd;

    /// <summary>How many credits equal one unit of <see cref="PegCurrencyCode"/>.</summary>
    public const decimal UnitsPerPegCurrency = 1m;

    public const int DecimalPlaces = 2;

    /// <summary>Credits are not a cash balance.</summary>
    public const bool IsCash = false;

    /// <summary>Credits are not refundable.</summary>
    public const bool IsRefundable = false;

    public static decimal Round(decimal amount) =>
        decimal.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero);
}
