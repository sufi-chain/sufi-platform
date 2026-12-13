using System.Globalization;

namespace SufiChain.SufiPlatform.SufiCRM.Components;

internal static class CrmMoney
{
    private static readonly NumberFormatInfo Grouped = new()
    {
        NumberGroupSeparator = ",",
        NumberDecimalSeparator = ".",
        NumberGroupSizes = [3]
    };

    public static string Format(decimal? amount, string? currency, Func<string, string> localize)
    {
        if (amount is null)
        {
            return "-";
        }

        var text = amount.Value.ToString("#,##0.##", Grouped);
        var label = Label(currency, localize);
        return string.IsNullOrEmpty(label) ? text : $"{text} {label}";
    }

    private static string Label(string? currency, Func<string, string> localize)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            return string.Empty;
        }

        var value = currency.Trim();
        if (value is "ریال" or "ريال")
        {
            return localize("Currency:IRR");
        }

        if (value is "تومان")
        {
            return localize("Currency:IRT");
        }

        return value.ToUpperInvariant() switch
        {
            "IRR" or "IR" or "RIAL" or "RIALS" => localize("Currency:IRR"),
            "IRT" or "TMN" or "TOMAN" or "TOMANS" => localize("Currency:IRT"),
            "USD" or "US$" or "$" => "$",
            _ => value
        };
    }
}
