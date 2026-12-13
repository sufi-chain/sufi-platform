namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// Which sender fields identify a CRM contact for an inbound chat message.
/// Email uses the From address. Telegram uses the user id, never the placeholder visitor id.
/// </summary>
public static class ChannelSenderContactRequests
{
    public const string TelegramPlaceholderVisitorId = "telegram";

    public static bool TryFromInbound(
        string connectorName,
        string? externalParticipantAddress,
        string? externalParticipantName,
        string? anonymousVisitorId,
        string? senderDisplayName,
        out ChannelSenderContactRequest request)
    {
        request = default;
        string? email = null;
        string? telegramUserId = null;

        if (string.Equals(connectorName, ChannelNames.Email, StringComparison.Ordinal))
        {
            email = string.IsNullOrWhiteSpace(externalParticipantAddress)
                ? null
                : externalParticipantAddress.Trim();
            if (email == null)
            {
                return false;
            }
        }
        else if (string.Equals(connectorName, ChannelNames.Telegram, StringComparison.Ordinal)
                 || string.Equals(connectorName, ChannelNames.TelegramUser, StringComparison.Ordinal))
        {
            telegramUserId = NormalizeTelegramUserId(anonymousVisitorId);
            if (telegramUserId == null)
            {
                return false;
            }
        }
        else
        {
            return false;
        }

        request = new ChannelSenderContactRequest(email, telegramUserId, FirstText(externalParticipantName, senderDisplayName));
        return true;
    }

    public static string? NormalizeTelegramUserId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return string.Equals(trimmed, TelegramPlaceholderVisitorId, StringComparison.OrdinalIgnoreCase)
            ? null
            : trimmed;
    }

    private static string? FirstText(string? first, string? second)
    {
        if (!string.IsNullOrWhiteSpace(first))
        {
            return first.Trim();
        }

        return string.IsNullOrWhiteSpace(second) ? null : second.Trim();
    }
}

public readonly record struct ChannelSenderContactRequest(string? Email, string? TelegramUserId, string? DisplayName);
