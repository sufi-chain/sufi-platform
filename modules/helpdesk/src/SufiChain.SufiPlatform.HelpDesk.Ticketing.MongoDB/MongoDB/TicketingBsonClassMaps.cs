using MongoDB.Bson.Serialization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;

/// <summary>
/// Ticket comments and events are stored in their own collections. The ticket
/// document must not embed them.
/// </summary>
public static class TicketingBsonClassMaps
{
    private static int _registered;

    public static void Register()
    {
        if (Interlocked.Exchange(ref _registered, 1) == 1)
        {
            return;
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(Ticket)))
        {
            BsonClassMap.RegisterClassMap<Ticket>(map =>
            {
                map.AutoMap();
                map.SetIgnoreExtraElements(true);
                map.UnmapProperty(ticket => ticket.Events);
                map.UnmapProperty(ticket => ticket.Comments);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(TicketComment)))
        {
            BsonClassMap.RegisterClassMap<TicketComment>(map =>
            {
                map.AutoMap();
                map.SetIgnoreExtraElements(true);
                map.UnmapProperty(comment => comment.Attachments);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(TicketEvent)))
        {
            BsonClassMap.RegisterClassMap<TicketEvent>(map =>
            {
                map.AutoMap();
                map.SetIgnoreExtraElements(true);
            });
        }
    }
}
