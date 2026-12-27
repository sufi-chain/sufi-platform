using System.Text;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;

/// <summary>
/// Detects an explicit visitor request for a person, and an AI reply that only promises one.
/// This is not a tool. An anonymous caller cannot invoke a write through it.
/// </summary>
public static class LiveChatHumanRequestMatcher
{
    private static readonly Regex EnglishRequestRegex = new(
        @"\b(human|agent|operator|real person|talk to a person|talk to someone)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly string[] RequestPhrases =
    [
        "اپراتور",
        "پشتیبان انسانی",
        "با یک نفر صحبت",
        "با شخص صحبت",
        "أريد التحدث مع شخص",
        "موظف",
        "hablar con una persona",
        "hablar con un agente",
        "operador",
        "persona real"
    ];

    private static readonly string[] PromisePhrases =
    [
        "connecting you",
        "connect you with",
        "در حال اتصال",
        "وصل می‌کنم",
        "وصل ميكنم",
        "conectándote",
        "conectandote",
        "te conecto",
        "جارٍ توصيل",
        "سأوصلك"
    ];

    public static bool IsExplicitRequest(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (EnglishRequestRegex.IsMatch(StripMarks(text)))
        {
            return true;
        }

        var folded = Fold(text);
        foreach (var phrase in RequestPhrases)
        {
            if (folded.Contains(Fold(phrase), StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public static bool PromisesHandoff(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var folded = Fold(text);
        foreach (var phrase in PromisePhrases)
        {
            if (folded.Contains(Fold(phrase), StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string StripMarks(string text) =>
        text.Replace("\u200c", string.Empty).Replace("\u200d", string.Empty);

    private static string Fold(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch is '\u200c' or '\u200d' || char.IsWhiteSpace(ch))
            {
                continue;
            }

            builder.Append(FoldLetter(ch));
        }

        return builder.ToString();
    }

    private static char FoldLetter(char ch) => ch switch
    {
        'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
        'ي' or 'ى' or 'ئ' => 'ی',
        'ك' => 'ک',
        'ة' => 'ه',
        'ؤ' => 'و',
        _ => char.ToLowerInvariant(ch)
    };
}
