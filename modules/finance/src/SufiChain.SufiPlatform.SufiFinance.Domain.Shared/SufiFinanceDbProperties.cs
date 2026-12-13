namespace SufiChain.SufiPlatform.SufiFinance;

/// <summary>Shared database conventions for the SufiFinance suite.</summary>
public static class SufiFinanceDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiFinance.";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "SufiFinance";
}
