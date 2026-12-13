namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

/// <summary>Database conventions for the SufiFinance.ExchangeRates bounded context.</summary>
public static class SufiFinanceExchangeRatesDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiFinance.ExchangeRates.";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "SufiFinanceExchangeRates";
}
