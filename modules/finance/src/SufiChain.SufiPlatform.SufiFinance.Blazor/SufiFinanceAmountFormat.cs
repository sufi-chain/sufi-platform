using System.Globalization;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.UI.Blazor.Timing;

namespace SufiChain.SufiPlatform.SufiFinance;

/// <summary>
/// Display amounts with the currency's precision. IRR has no decimals (FIN-30).
/// </summary>
public static class SufiFinanceAmountFormat
{
    public static string Format(decimal amount, string? currencyCode, int? precision = null, CultureInfo? culture = null)
    {
        var decimals = precision ?? DefaultPrecision(currencyCode);
        if (decimals < 0)
        {
            decimals = 0;
        }

        culture ??= CultureInfo.CurrentCulture;
        var rounded = Math.Round(amount, decimals, MidpointRounding.AwayFromZero);
        var text = SufiMoneyFormat.LocalizeDigits(rounded.ToString("N" + decimals, culture), culture);
        return string.IsNullOrWhiteSpace(currencyCode) ? text : text + " " + currencyCode.Trim();
    }

    public static int DefaultPrecision(string? currencyCode) =>
        currencyCode?.Trim().ToUpperInvariant() switch
        {
            "IRR" or "IRT" or "JPY" or "KRW" or "VND" => 0,
            "BHD" or "KWD" or "OMR" => 3,
            _ => SufiMoneyFormat.Decimals
        };
}

/// <summary>
/// Ledger instants in the tenant zone, with the zone id on the label (FIN-30).
/// </summary>
public static class SufiFinanceUserTime
{
    public static string Format(DateTime value, TimeZoneInfo? zone = null)
    {
        zone ??= UserTimeZoneDisplay.DefaultZone;
        var local = UserTimeZoneDisplay.ToDisplayTime(value, zone);
        return string.Create(CultureInfo.InvariantCulture, $"{local:yyyy-MM-dd HH:mm} ({zone.Id})");
    }
}
