namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Hooshvare;

public static class WalletOpsHooshvareKeys
{
    public const string Key = "SufiFinance:WalletOps";
    public const string LocalizationResourceName = "SufiFinance";
    public const int EntityVersion = 1;

    public static class Tools
    {
        public const string ListWallets = "finance.list_wallets";
        public const string GetWallet = "finance.get_wallet";
    }

    public static class Context
    {
        public const string WalletId = "walletId";
        public const string CurrencyCode = "currencyCode";
    }

    public static class Shortcuts
    {
        public const string ExplainWallet = "ExplainWallet";
        public const string ListWallets = "ListWallets";
    }
}
