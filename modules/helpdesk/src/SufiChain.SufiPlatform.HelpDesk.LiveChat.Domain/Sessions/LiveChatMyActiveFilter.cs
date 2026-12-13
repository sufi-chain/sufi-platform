using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

public static class LiveChatMyActiveFilter
{
    public static IQueryable<LiveChatSessionProfile> Apply(
        IQueryable<LiveChatSessionProfile> query,
        Guid operatorUserId,
        Guid? inboxId)
    {
        query = query.Where(session =>
            session.HandoffMode == HandoffMode.Operator &&
            session.AssignedOperatorId == operatorUserId &&
            session.ClosedAt == null);

        if (inboxId.HasValue)
        {
            var id = inboxId.Value;
            query = query.Where(session => session.InboxId == id);
        }

        return query;
    }
}
