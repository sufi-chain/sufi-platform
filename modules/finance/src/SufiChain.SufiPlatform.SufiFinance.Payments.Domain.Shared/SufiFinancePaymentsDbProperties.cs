namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>Database conventions for the SufiFinance.Payments bounded context.</summary>
public static class SufiFinancePaymentsDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiFinance.Payments.";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "SufiFinancePayments";
}
