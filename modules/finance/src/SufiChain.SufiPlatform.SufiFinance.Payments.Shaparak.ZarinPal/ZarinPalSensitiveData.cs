using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;

public static class ZarinPalSensitiveData
{
    private static readonly Regex PanPattern = new(@"\d{13,19}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string Redact(string? text, params string?[] secrets)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var redacted = PanPattern.Replace(text, "***");
        foreach (var secret in secrets)
        {
            if (string.IsNullOrWhiteSpace(secret) || secret.Length < 6)
            {
                continue;
            }

            redacted = redacted.Replace(secret, "***", StringComparison.Ordinal);
        }

        return redacted;
    }

    public static string? MaskCardPan(string? cardPan)
    {
        if (string.IsNullOrWhiteSpace(cardPan))
        {
            return null;
        }

        var trimmed = cardPan.Trim();
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (digits.Length is < 13 or > 19)
        {
            return trimmed.Contains('*', StringComparison.Ordinal) ? trimmed : null;
        }

        if (trimmed.Contains('*', StringComparison.Ordinal) && !PanPattern.IsMatch(trimmed))
        {
            return trimmed;
        }

        return string.Concat(
            digits.AsSpan(0, 6),
            new string('*', digits.Length - 10),
            digits.AsSpan(digits.Length - 4));
    }
}
