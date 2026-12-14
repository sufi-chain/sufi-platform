namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// Connector binding stored on a channel. SMS and WhatsApp are later types.
/// </summary>
public enum ChannelConnectorType
{
    TelegramUser = 0,

    TelegramBot = 1,

    EmailMailbox = 2,

    LiveChatInbox = 3
}
