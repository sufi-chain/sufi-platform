using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// One warning per embed token. The fingerprint is the first 8 hex characters of SHA-256.
/// The token itself is never logged.
/// </summary>
public static class LiveChatEmbedRejectionLog
{
    public const string Unknown = "Unknown";

    private static readonly ConcurrentDictionary<string, byte> Seen = new(StringComparer.Ordinal);

    public static string Fingerprint(string token)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(token));
        var chars = new char[8];
        for (var i = 0; i < 4; i++)
        {
            chars[i * 2] = ToHex(hash[i] >> 4);
            chars[i * 2 + 1] = ToHex(hash[i] & 0xF);
        }

        return new string(chars);
    }

    private static char ToHex(int value) => (char)(value < 10 ? '0' + value : 'a' + (value - 10));

    public static bool TryBegin(string fingerprint) => Seen.TryAdd(fingerprint, 0);

    public static string? HostOnly(string? origin)
    {
        if (string.IsNullOrWhiteSpace(origin))
        {
            return null;
        }

        return Uri.TryCreate(origin, UriKind.Absolute, out var uri) ? uri.Host : null;
    }
}
