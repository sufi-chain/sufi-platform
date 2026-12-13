using SufiChain.SufiPlatform.HelpDesk.Ticketing.Engines;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Engines;

public static class TicketNotificationAudience
{
    public static List<Guid> ExplicitUserIds(TicketNotificationContext context)
    {
        var ids = new List<Guid>();
        if (!context.LimitToExtraRecipients)
        {
            if (context.RequesterUserId is Guid requester && requester != Guid.Empty)
            {
                ids.Add(requester);
            }

            if (context.AssigneeId is Guid assignee && assignee != Guid.Empty && assignee != context.RequesterUserId)
            {
                ids.Add(assignee);
            }
        }

        if (context.ExtraRecipientUserIds != null)
        {
            foreach (var id in context.ExtraRecipientUserIds)
            {
                if (id == Guid.Empty || id == context.ActorUserId || ids.Contains(id))
                {
                    continue;
                }

                ids.Add(id);
            }
        }

        return ids;
    }
}
