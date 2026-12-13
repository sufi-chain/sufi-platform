namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>Database conventions for the SufiFinance.Wallets bounded context.</summary>
public static class SufiFinanceWalletsDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiFinance.Wallets.";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "SufiFinanceWallets";
}
