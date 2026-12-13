using System.Globalization;
using System.Text;

namespace SufiChain.SufiPlatform.HelpDesk;

public static class HelpDeskDisplayNumbers
{
    private static readonly string[] PersianDigits = ["۰", "۱", "۲", "۳", "۴", "۵", "۶", "۷", "۸", "۹"];

    public static string FormatCount(int value, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentUICulture;
        var text = value.ToString(CultureInfo.InvariantCulture);
        if (!string.Equals(culture.TwoLetterISOLanguageName, "fa", StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            builder.Append(character is >= '0' and <= '9' ? PersianDigits[character - '0'] : character);
        }

        return builder.ToString();
    }

    public static string FormatTemplate(string template, int first, int second, CultureInfo? culture = null)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            template,
            FormatCount(first, culture),
            FormatCount(second, culture));
    }
}
