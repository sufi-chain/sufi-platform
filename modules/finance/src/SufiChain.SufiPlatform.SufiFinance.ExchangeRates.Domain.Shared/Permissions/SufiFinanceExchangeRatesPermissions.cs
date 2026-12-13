namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;

public static class SufiFinanceExchangeRatesPermissions
{
    public const string GroupName = "SufiFinance.ExchangeRates";
    public const string Default = GroupName + ".View";
    public const string Admin = GroupName + ".Admin";
    public const string ManageProviders = GroupName + ".ManageProviders";
    public const string ManageRates = GroupName + ".ManageRates";
}
