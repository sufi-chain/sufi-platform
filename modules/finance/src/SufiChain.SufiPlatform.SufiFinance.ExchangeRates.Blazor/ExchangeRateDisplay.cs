using System.Globalization;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor;

/// <summary>
/// sufi-chain#408 (QA 408-1): rates are stored with 18 decimals (600000.000000000000000000);
/// the grids show a readable number and a localized provider name.
/// </summary>
public static class ExchangeRateDisplay
{
    public const string ManualProviderKey = "manual";

    public static string FormatRate(decimal rate) =>
        rate.ToString("#,0.######", CultureInfo.CurrentCulture);

    public static bool IsManualProvider(string? providerKey) =>
        string.Equals(providerKey?.Trim(), ManualProviderKey, StringComparison.OrdinalIgnoreCase);
}