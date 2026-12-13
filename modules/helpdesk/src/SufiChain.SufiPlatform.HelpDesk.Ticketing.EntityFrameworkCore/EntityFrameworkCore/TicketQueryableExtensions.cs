using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;

public static class TicketQueryableExtensions
{
    public static IQueryable<Ticket> IncludeDetails(this IQueryable<Ticket> queryable, bool include = true)
    {
        if (!include)
        {
            return queryable;
        }

        return queryable
            .Include(x => x.Comments)
                .ThenInclude(x => x.Attachments)
            .Include(x => x.Events);
    }
}
