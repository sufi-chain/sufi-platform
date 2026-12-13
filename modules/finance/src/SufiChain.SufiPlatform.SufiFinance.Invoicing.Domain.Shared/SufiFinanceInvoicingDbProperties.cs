namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

/// <summary>Database conventions for the SufiFinance.Invoicing bounded context.</summary>
public static class SufiFinanceInvoicingDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiFinance.Invoicing.";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "SufiFinanceInvoicing";
}
