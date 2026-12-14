using System.Security.Cryptography;
using System.Text;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// HMAC-SHA256 used by the open-source host and a commercial edge relay.
/// Canonical string is method, path, unix timestamp, and the lowercase SHA-256 of the body,
/// separated by newlines. The signature is lowercase hex.
/// </summary>
public static class TelegramHmac
{
    public const string SignatureHeader = "X-Sufi-Signature";

    public const string TimestampHeader = "X-Sufi-Timestamp";

    public static readonly TimeSpan AllowedSkew = TimeSpan.FromMinutes(5);

    public static string ComputeSignature(string method, string path, string timestamp, byte[] body, string sharedKey)
    {
        byte[] bodyHash;
        using (var sha = SHA256.Create())
        {
            bodyHash = sha.ComputeHash(body ?? Array.Empty<byte>());
        }

        var canonical = string.Join(
            "\n",
            method ?? string.Empty,
            path ?? string.Empty,
            timestamp ?? string.Empty,
            ToHex(bodyHash));
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(sharedKey ?? string.Empty));
        return ToHex(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical)));
    }

    public static bool IsTimestampValid(string? timestamp)
    {
        if (string.IsNullOrWhiteSpace(timestamp) || !long.TryParse(timestamp, out var seconds))
        {
            return false;
        }

        var seen = DateTimeOffset.FromUnixTimeSeconds(seconds);
        return (DateTimeOffset.UtcNow - seen).Duration() <= AllowedSkew;
    }

    private static string ToHex(byte[] bytes)
    {
        var chars = new char[bytes.Length * 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            var value = bytes[i];
            chars[i * 2] = Hex(value >> 4);
            chars[i * 2 + 1] = Hex(value & 0xF);
        }

        return new string(chars);
    }

    private static char Hex(int value) => (char)(value < 10 ? '0' + value : 'a' + (value - 10));
}
