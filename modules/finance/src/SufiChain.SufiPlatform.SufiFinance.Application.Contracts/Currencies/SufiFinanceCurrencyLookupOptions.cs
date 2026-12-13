using SufiChain.SufiPlatform.SufiFinance.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

/// <summary>
/// sufi-chain#483: permissions that may read the active-currency lookup. Any one of them is enough.
/// A module whose pages use the currency picker adds its own view permission here, so its users don't also need
/// the currencies admin permission.
/// </summary>
public class SufiFinanceCurrencyLookupOptions
{
    public HashSet<string> ReadPermissions { get; } = new(StringComparer.Ordinal) { SufiFinancePermissions.Currencies.Default };
}
