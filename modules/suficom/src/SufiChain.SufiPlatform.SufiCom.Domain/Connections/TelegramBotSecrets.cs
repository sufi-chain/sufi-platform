using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Packs the bot token and webhook secret before encryption. The packed JSON is not what is stored.
/// </summary>
public static class TelegramBotSecrets
{
    public static string Pack(string botToken, string webhookSecret)
    {
        return JsonSerializer.Serialize(new Payload
        {
            Token = botToken,
            Secret = webhookSecret
        });
    }

    public static bool TryUnpack(string? packed, out string? botToken, out string? webhookSecret)
    {
        botToken = null;
        webhookSecret = null;
        if (string.IsNullOrWhiteSpace(packed))
        {
            return false;
        }

        try
        {
            var payload = JsonSerializer.Deserialize<Payload>(packed);
            if (payload == null || string.IsNullOrWhiteSpace(payload.Token))
            {
                return false;
            }

            botToken = payload.Token;
            webhookSecret = payload.Secret;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static string? ReadUserName(string raw)
    {
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
            if (!document.RootElement.TryGetProperty("result", out var result) ||
                !result.TryGetProperty("username", out var username) ||
                username.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            var value = username.GetString();
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool FixedEquals(string? actual, string? expected)
    {
        var left = Encoding.UTF8.GetBytes(actual ?? string.Empty);
        var right = Encoding.UTF8.GetBytes(expected ?? string.Empty);
        if (left.Length != right.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(left, right);
    }

    public static string CreateWebhookSecret()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    }

    private sealed class Payload
    {
        public string? Token { get; set; }

        public string? Secret { get; set; }
    }
}
