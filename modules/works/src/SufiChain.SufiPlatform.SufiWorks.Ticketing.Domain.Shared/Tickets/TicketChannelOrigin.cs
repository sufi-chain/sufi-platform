namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Origin channel of a ticket. Mirrors Communications <c>ChannelOrigin</c> values so a ticket
/// created from a conversation can carry its originating channel without depending on
/// Chat assemblies in this contract layer.
/// </summary>
public enum TicketChannelOrigin
{
    Unknown = 0,
    Web = 1,
    Email = 2,
    Api = 3,
    Chat = 4,
    Phone = 5,
    Other = 99
}

/// <summary>
/// Maps a Chat channel origin string (stored on the linked conversation) to a
/// <see cref="TicketChannelOrigin"/> value owned by Ticketing.
/// </summary>
public static class TicketChannelOriginMapper
{
    public static TicketChannelOrigin FromChatChannel(string? channelOrigin)
    {
        return channelOrigin?.ToLowerInvariant() switch
        {
            "web" => TicketChannelOrigin.Web,
            "email" => TicketChannelOrigin.Email,
            "api" => TicketChannelOrigin.Api,
            "chat" => TicketChannelOrigin.Chat,
            "phone" => TicketChannelOrigin.Phone,
            _ => TicketChannelOrigin.Unknown
        };
    }
}
