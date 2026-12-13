using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

public sealed class BotChannelSecretPayload
{
    public string? WebhookSecret { get; set; }

    public string? BotToken { get; set; }
}

public static class BotChannelSecrets
{
    public static string? Encrypt(IStringEncryptionService encryption, string? webhookSecret, string? botToken)
    {
        if (string.IsNullOrEmpty(webhookSecret) && string.IsNullOrEmpty(botToken))
        {
            return null;
        }

        var payload = string.IsNullOrEmpty(botToken)
            ? webhookSecret!
            : JsonSerializer.Serialize(new BotChannelSecretPayload
            {
                WebhookSecret = webhookSecret,
                BotToken = botToken
            });
        return encryption.Encrypt(payload);
    }

    public static BotChannelSecretPayload Decrypt(IStringEncryptionService encryption, string? blob)
    {
        if (string.IsNullOrWhiteSpace(blob))
        {
            return new BotChannelSecretPayload();
        }

        var plain = encryption.Decrypt(blob);
        if (string.IsNullOrEmpty(plain))
        {
            return new BotChannelSecretPayload();
        }

        if (plain.StartsWith('{'))
        {
            try
            {
                return JsonSerializer.Deserialize<BotChannelSecretPayload>(plain) ?? new BotChannelSecretPayload();
            }
            catch (JsonException)
            {
                return new BotChannelSecretPayload { WebhookSecret = plain };
            }
        }

        return new BotChannelSecretPayload { WebhookSecret = plain };
    }

    public static bool FixedEquals(string? left, string? right)
    {
        var a = Encoding.UTF8.GetBytes(left ?? string.Empty);
        var b = Encoding.UTF8.GetBytes(right ?? string.Empty);
        if (a.Length == 0 || b.Length == 0 || a.Length != b.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
