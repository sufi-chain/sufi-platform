using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;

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
