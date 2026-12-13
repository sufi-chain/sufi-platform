using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// Normalizes the external account key stored on a channel connector.
/// Identifier accounts use the canonical guid text so the same account cannot be bound twice.
/// </summary>
public static class ChannelAccountKey
{
    public static string Normalize(ChannelConnectorType connectorType, string externalAccountKey)
    {
        var trimmed = Check.NotNullOrWhiteSpace(externalAccountKey, nameof(externalAccountKey)).Trim();
        if (UsesIdentifier(connectorType) && Guid.TryParse(trimmed, out var id))
        {
            return id.ToString("D");
        }

        return trimmed;
    }

    public static bool UsesIdentifier(ChannelConnectorType connectorType)
    {
        return connectorType is ChannelConnectorType.TelegramUser
            or ChannelConnectorType.TelegramBot
            or ChannelConnectorType.LiveChatInbox;
    }
}
