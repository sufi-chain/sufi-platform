namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

public enum PdfPageTextDecision
{
    Accept = 0,
    Render = 1
}

/// <summary>
/// Decides whether PdfPig's extracted page text can be trusted. PdfPig has no RTL support and many Persian PDFs
/// lack valid ToUnicode maps, so any Arabic-script, garbled, or near-empty page is rendered and read by vision.
/// </summary>
public static class PdfPageTextQualityGate
{
    private const int MinimumLetters = 20;
    private const double MinimumLetterRatio = 0.5;

    public static PdfPageTextDecision Classify(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return PdfPageTextDecision.Render;
        }

        var letters = 0;
        var visible = 0;
        foreach (var character in text)
        {
            if (character == '\uFFFD' || character is >= '\uE000' and <= '\uF8FF' || IsArabicScript(character))
            {
                return PdfPageTextDecision.Render;
            }

            if (char.IsWhiteSpace(character))
            {
                continue;
            }

            visible++;
            if (char.IsLetterOrDigit(character))
            {
                letters++;
            }
        }

        return letters < MinimumLetters || (double)letters / visible < MinimumLetterRatio
            ? PdfPageTextDecision.Render
            : PdfPageTextDecision.Accept;
    }

    public static bool IsArabicScript(char character) =>
        character is >= '\u0600' and <= '\u06FF'
            or >= '\u0750' and <= '\u077F'
            or >= '\u08A0' and <= '\u08FF'
            or >= '\uFB50' and <= '\uFDFF'
            or >= '\uFE70' and <= '\uFEFE';
}
