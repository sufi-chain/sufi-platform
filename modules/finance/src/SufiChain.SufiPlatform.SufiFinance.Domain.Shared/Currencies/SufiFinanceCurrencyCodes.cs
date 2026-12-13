namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public static class SufiFinanceCurrencyCodes
{
    public const string Irr = "IRR";
    public const string Irt = "IRT";
    public const string Usd = "USD";
    public const string Eur = "EUR";
    public const string Gbp = "GBP";
    public const string Aed = "AED";
    public const string Try = "TRY";
    public const string Usdt = "USDT";

    /// <summary>
    /// AI Credit. One AIC equals one USD.
    /// Two decimal places, half away from zero.
    /// A credit is a non-refundable usage allowance. It is not cash.
    /// See <see cref="AiCreditUnit"/>.
    /// </summary>
    public const string Aic = "AIC";
}
