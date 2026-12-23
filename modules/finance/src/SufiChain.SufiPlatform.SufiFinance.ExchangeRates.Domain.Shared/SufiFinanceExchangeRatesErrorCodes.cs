namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public static class SufiFinanceExchangeRatesErrorCodes
{
    public const string Namespace = "SufiFinance.ExchangeRates";
    public const string InvalidRate = Namespace + ":InvalidRate";
    public const string SameCurrency = Namespace + ":SameCurrency";
    public const string RateNotFound = Namespace + ":RateNotFound";
    public const string ManualRateOnly = Namespace + ":ManualRateOnly";
    public const string RateStale = Namespace + ":RateStale";
    public const string QuoteExpired = Namespace + ":QuoteExpired";
    public const string InvalidAmount = Namespace + ":InvalidAmount";
    public const string ProviderNotFound = Namespace + ":ProviderNotFound";
    public const string ProviderKeyAlreadyExists = Namespace + ":ProviderKeyAlreadyExists";
    public const string ProviderInactive = Namespace + ":ProviderInactive";
    public const string InvalidPrecision = Namespace + ":InvalidPrecision";
    public const string InvalidProviderUrl = Namespace + ":InvalidProviderUrl";
}
