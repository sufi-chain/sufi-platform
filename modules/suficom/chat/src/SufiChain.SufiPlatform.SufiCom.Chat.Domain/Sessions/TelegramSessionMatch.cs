using SufiChain.SufiPlatform.SufiCom.Channels;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

/// <summary>
/// An existing Telegram thread for a CRM contact. A linked contact id wins.
/// A private chat also matches when the thread id or participant address is the Telegram user id.
/// </summary>
public static class TelegramSessionMatch
{
    public static bool IsMatch(ChatSession session, Guid contactId, string? telegramUserId)
    {
        var metadata = session.GetConnectorMetadata();
        if (metadata == null || !IsTelegram(metadata.ConnectorName))
        {
            return false;
        }

        if (contactId != Guid.Empty && session.ContactId == contactId)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(telegramUserId))
        {
            return false;
        }

        var id = telegramUserId.Trim();
        return string.Equals(metadata.ExternalThreadId, id, StringComparison.Ordinal)
               || string.Equals(metadata.ExternalParticipantAddress, id, StringComparison.Ordinal);
    }

    public static bool IsTelegram(string? connectorName)
    {
        return string.Equals(connectorName, ChannelNames.TelegramUser, StringComparison.OrdinalIgnoreCase)
               || string.Equals(connectorName, ChannelNames.Telegram, StringComparison.OrdinalIgnoreCase);
    }
}
