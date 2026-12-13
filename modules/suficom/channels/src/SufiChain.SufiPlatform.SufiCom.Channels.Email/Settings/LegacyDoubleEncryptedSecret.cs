namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;

/// <summary>
/// One-time fix-up for email connector passwords saved before sufi-chain#458.
/// Those values were encrypted by the app service and again by the <c>isEncrypted</c> setting,
/// so one decrypt on read still left ciphertext. This removes the extra layer when it is present.
/// </summary>
public static class LegacyDoubleEncryptedSecret
{
    public static string? Unwrap(string? value, Func<string, string?> decrypt)
    {
        if (string.IsNullOrWhiteSpace(value) || !LooksLikeCipherText(value))
        {
            return value;
        }

        try
        {
            var inner = decrypt(value);
            return IsPlausibleSecret(inner) ? inner : value;
        }
        catch
        {
            return value;
        }
    }

    private static bool LooksLikeCipherText(string value)
    {
        if (value.Length < 24 || value.Length % 4 != 0)
        {
            return false;
        }

        try
        {
            var bytes = Convert.FromBase64String(value);
            return bytes.Length >= 16 && bytes.Length % 16 == 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsPlausibleSecret(string? value)
    {
        return !string.IsNullOrEmpty(value) && value.All(c => !char.IsControl(c) && c != '\uFFFD');
    }
}