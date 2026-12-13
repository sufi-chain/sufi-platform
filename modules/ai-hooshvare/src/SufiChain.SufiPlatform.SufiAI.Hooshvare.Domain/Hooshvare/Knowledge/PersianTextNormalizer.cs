using System;
using System.Globalization;
using System.Text;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

/// <summary>
/// Persian-aware normalization shared by indexed Markdown, retrieval queries, and keyword search
/// so both sides compare the same text. Folds Arabic presentation forms and Arabic Yeh/Kaf, strips
/// tatweel, combining marks, and invisible bidi/joiner controls, keeps ZWNJ (the Persian half-space),
/// and tidies whitespace. Digits are left as written. <see cref="NormalizeForSearch"/> drops ZWNJ so a
/// keyword matches either spelling without embeddings.
/// </summary>
public static class PersianTextNormalizer
{
    private const char Zwnj = '\u200C';

    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var folded = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (IsPresentationForm(character))
            {
                folded.Append(character.ToString().Normalize(NormalizationForm.FormKC));
                continue;
            }

            folded.Append(character);
        }

        var output = new StringBuilder(folded.Length);
        var lineStart = true;
        var pendingSpace = false;
        for (var index = 0; index < folded.Length; index++)
        {
            var character = MapLetter(folded[index]);
            if (IsRemovable(character))
            {
                continue;
            }

            if (character == '\r')
            {
                if (index + 1 < folded.Length && folded[index + 1] == '\n')
                {
                    continue;
                }

                character = '\n';
            }

            if (character == '\n')
            {
                TrimTrailingSpaces(output);
                output.Append('\n');
                lineStart = true;
                pendingSpace = false;
                continue;
            }

            if (character == '\u00A0' || (character != '\t' && char.IsWhiteSpace(character)))
            {
                character = ' ';
            }

            if (character is ' ' or '\t')
            {
                if (lineStart)
                {
                    output.Append(character);
                }
                else
                {
                    pendingSpace = true;
                }

                continue;
            }

            if (character == Zwnj && (lineStart || pendingSpace || EndsWith(output, Zwnj)))
            {
                continue;
            }

            if (pendingSpace)
            {
                if (EndsWith(output, Zwnj))
                {
                    output.Length--;
                }

                output.Append(' ');
                pendingSpace = false;
            }

            output.Append(character);
            lineStart = false;
        }

        TrimTrailingSpaces(output);
        return CollapseBlankLines(output.ToString()).Trim('\n');
    }

    /// <summary>
    /// Keyword fold of <see cref="Normalize"/>. Drops the half-space and collapses whitespace so
    /// «پشتیبانی» matches Arabic Yeh/Kaf, ZWNJ, and diacritic variants of the same letters.
    /// </summary>
    public static string NormalizeForSearch(string? text)
    {
        var normalized = Normalize(text);
        if (normalized.Length == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(normalized.Length);
        var pendingSpace = false;
        foreach (var character in normalized)
        {
            if (character == Zwnj)
            {
                continue;
            }

            if (character is ' ' or '\t' or '\n')
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    private static char MapLetter(char character) => character switch
    {
        '\u064A' or '\u0649' => '\u06CC',
        '\u0643' => '\u06A9',
        _ => character
    };

    private static bool IsPresentationForm(char character) =>
        character is >= '\uFB50' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFE';

    private static bool IsRemovable(char character) =>
        character is '\u0640' or '\u200B' or '\u200D' or '\u200E' or '\u200F' or '\uFEFF'
            or >= '\u202A' and <= '\u202E'
            or >= '\u2066' and <= '\u2069'
        || CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark;

    private static bool EndsWith(StringBuilder builder, char character) =>
        builder.Length > 0 && builder[^1] == character;

    private static void TrimTrailingSpaces(StringBuilder builder)
    {
        while (builder.Length > 0 && builder[^1] is ' ' or '\t' or Zwnj)
        {
            builder.Length--;
        }
    }

    private static string CollapseBlankLines(string text)
    {
        var builder = new StringBuilder(text.Length);
        var newlineRun = 0;
        foreach (var character in text)
        {
            if (character == '\n')
            {
                newlineRun++;
                if (newlineRun > 2)
                {
                    continue;
                }
            }
            else
            {
                newlineRun = 0;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }
}
