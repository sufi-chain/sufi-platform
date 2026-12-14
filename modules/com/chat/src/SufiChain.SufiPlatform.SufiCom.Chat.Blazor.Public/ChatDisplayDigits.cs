using System.Globalization;
using System.Text;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

/// <summary>
/// Shows chat times and dates with Persian digits under a Persian UI culture (#464 scope 7).
/// Other cultures keep their own digits.
/// </summary>
public static class ChatDisplayDigits
{
    public static string Localize(string? text, CultureInfo? culture = null)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        culture ??= CultureInfo.CurrentUICulture;
        if (!string.Equals(culture.TwoLetterISOLanguageName, "fa", System.StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            builder.Append(ch is >= '0' and <= '9' ? (char)('\u06F0' + (ch - '0')) : ch);
        }

        return builder.ToString();
    }
}
