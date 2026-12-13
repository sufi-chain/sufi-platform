using SufiChain.SufiPlatform.SufiAI;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Names the language of the first user message when the script is unambiguous.
/// A locked name is appended to <see cref="HooshvareReplyPolicy"/> so later English
/// tool text does not switch the reply.
/// </summary>
public static class HooshvareReplyLanguage
{
    public static string? Detect(IEnumerable<HooshvareChatMessageDto>? history, string? currentMessage)
    {
        return Describe(FirstUserText(history, currentMessage));
    }

    public static string? Describe(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var persian = 0;
        var arabicYehOrTeh = 0;
        var arabicScript = 0;
        var latin = 0;
        var spanishMark = 0;

        foreach (var character in text)
        {
            if (IsPersianSpecific(character))
            {
                persian++;
                arabicScript++;
            }
            else if (character is '\u064A' or '\u0629')
            {
                arabicYehOrTeh++;
                arabicScript++;
            }
            else if (character is >= '\u0600' and <= '\u06FF')
            {
                arabicScript++;
            }
            else if (IsSpanishMark(character))
            {
                spanishMark++;
                latin++;
            }
            else if (char.IsAsciiLetter(character))
            {
                latin++;
            }
        }

        if (persian > 0)
        {
            return "Persian";
        }

        if (arabicYehOrTeh > 0 && arabicScript > latin)
        {
            return "Arabic";
        }

        if (spanishMark > 0 && latin > arabicScript)
        {
            return "Spanish";
        }

        return null;
    }

    private static string? FirstUserText(IEnumerable<HooshvareChatMessageDto>? history, string? currentMessage)
    {
        if (history != null)
        {
            foreach (var message in history)
            {
                if (string.Equals(message.Role, SufiAIChatRoles.User, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(message.Content))
                {
                    return message.Content;
                }
            }
        }

        return string.IsNullOrWhiteSpace(currentMessage) ? null : currentMessage;
    }

    private static bool IsPersianSpecific(char character) =>
        character is '\u067E' or '\u0686' or '\u0698' or '\u06AF' or '\u06A9' or '\u06CC' or '\u06C0';

    private static bool IsSpanishMark(char character) =>
        character is 'ñ' or 'Ñ' or '¿' or '¡' or 'á' or 'é' or 'í' or 'ó' or 'ú' or 'ü'
            or 'Á' or 'É' or 'Í' or 'Ó' or 'Ú' or 'Ü';
}
