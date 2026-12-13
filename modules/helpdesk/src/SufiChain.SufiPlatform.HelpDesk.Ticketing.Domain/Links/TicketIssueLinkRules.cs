using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public static class TicketIssueLinkRules
{
    public static void EnsureDistinct(Guid leftTicketId, Guid rightTicketId)
    {
        if (leftTicketId == Guid.Empty || rightTicketId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.TicketNotFound)
                .WithData("TicketId", leftTicketId == Guid.Empty ? leftTicketId : rightTicketId);
        }

        if (leftTicketId == rightTicketId)
        {
            throw new BusinessException(TicketingErrorCodes.IssueLinkSelf)
                .WithData("TicketId", leftTicketId);
        }
    }

    /// <summary>
    /// Stores every row as source —outward→ target. An inward choice swaps the tickets.
    /// </summary>
    public static (Guid SourceTicketId, Guid TargetTicketId) Orient(
        Guid currentTicketId,
        Guid otherTicketId,
        TicketIssueLinkDirection direction)
    {
        EnsureDistinct(currentTicketId, otherTicketId);
        return direction == TicketIssueLinkDirection.Inward
            ? (otherTicketId, currentTicketId)
            : (currentTicketId, otherTicketId);
    }

    public static void EnsureNotDuplicate(
        IEnumerable<TicketIssueLink> existing,
        Guid linkTypeId,
        Guid sourceTicketId,
        Guid targetTicketId,
        bool symmetric)
    {
        foreach (var link in existing)
        {
            if (link.LinkTypeId != linkTypeId)
            {
                continue;
            }

            var sameDirection = link.SourceTicketId == sourceTicketId && link.TargetTicketId == targetTicketId;
            var opposite = link.SourceTicketId == targetTicketId && link.TargetTicketId == sourceTicketId;
            if (sameDirection || (symmetric && opposite))
            {
                throw new BusinessException(TicketingErrorCodes.IssueLinkDuplicate)
                    .WithData("LinkTypeId", linkTypeId)
                    .WithData("SourceTicketId", sourceTicketId)
                    .WithData("TargetTicketId", targetTicketId);
            }
        }
    }
}
