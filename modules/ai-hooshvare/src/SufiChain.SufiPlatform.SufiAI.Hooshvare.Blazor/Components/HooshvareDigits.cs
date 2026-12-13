using System.Globalization;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;

/// <summary>Formats numbers with Persian digits in the fa UI and Latin digits elsewhere (G-156).</summary>
public static class HooshvareDigits
{
    public static string ToUiDigits(int number) => ToUiDigits(number, CultureInfo.CurrentUICulture);

    public static string ToUiDigits(int number, CultureInfo culture)
    {
        var text = number.ToString(CultureInfo.InvariantCulture);
        return culture.TwoLetterISOLanguageName == "fa"
            ? string.Concat(text.Select(c => char.IsAsciiDigit(c) ? (char)('\u06F0' + (c - '0')) : c))
            : text;
    }
}
