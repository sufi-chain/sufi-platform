using System.Text;

namespace SufiChain.SufiPlatform.SufiCMS.Html;

/// <summary>
/// Page JS and CSS are Unicode text from the editor through draft storage.
/// Hashing and the public asset response encode that text as UTF-8.
/// A value whose code points all fit in ISO-8859-1, and whose bytes are valid UTF-8 for a different
/// non-ASCII string, is one Latin-1 misread of UTF-8. That value is repaired, at most twice.
/// Text that already contains a character outside Latin-1, including Persian and Arabic, is unchanged.
/// </summary>
public static class CmsPageCodeEncoding
{
    private const int MaxRepairs = 2;

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var current = value;
        for (var pass = 0; pass < MaxRepairs; pass++)
        {
            if (!TryRepairLatin1OfUtf8(current, out var repaired))
            {
                return current;
            }

            current = repaired;
        }

        return current;
    }

    private static bool TryRepairLatin1OfUtf8(string value, out string repaired)
    {
        repaired = value;
        var bytes = new byte[value.Length];
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character > 0xFF)
            {
                return false;
            }

            bytes[index] = (byte)character;
        }

        if (!TryDecodeUtf8(bytes, out repaired))
        {
            return false;
        }

        if (string.Equals(repaired, value, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in repaired)
        {
            if (character > 0x7F)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryDecodeUtf8(byte[] bytes, out string text)
    {
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        try
        {
            text = encoding.GetString(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            text = string.Empty;
            return false;
        }
    }
}
