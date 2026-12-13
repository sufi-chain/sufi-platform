using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

/// <summary>
/// Parent links follow Epic → Story → Subtask. A link is refused when it would cycle or skip a rank.
/// </summary>
public static class TicketHierarchyRules
{
    public static IReadOnlyList<Guid> Ancestors(Guid? startId, Func<Guid, Guid?> parentOf)
    {
        var chain = new List<Guid>();
        var seen = new HashSet<Guid>();
        var current = startId;
        while (current.HasValue && chain.Count < TicketingConsts.MaxIssueHierarchyDepth)
        {
            if (!seen.Add(current.Value))
            {
                chain.Add(current.Value);
                break;
            }

            chain.Add(current.Value);
            current = parentOf(current.Value);
        }

        return chain;
    }

    public static void Ensure(
        Guid childTicketId,
        TicketIssueType childType,
        Guid? parentTicketId,
        TicketIssueType? parentType,
        IReadOnlyCollection<Guid> ancestorTicketIds)
    {
        if (!parentTicketId.HasValue)
        {
            return;
        }

        if (parentType == null)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentNotFound)
                .WithData("ParentTicketId", parentTicketId.Value);
        }

        if (parentTicketId.Value == childTicketId || ancestorTicketIds.Contains(childTicketId))
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentCycle)
                .WithData("TicketId", childTicketId)
                .WithData("ParentTicketId", parentTicketId.Value);
        }

        if (childType.ProjectId != parentType.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentProject)
                .WithData("ChildProjectId", childType.ProjectId)
                .WithData("ParentProjectId", parentType.ProjectId);
        }

        if ((int)childType.Level != (int)parentType.Level + 1)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentLevel)
                .WithData("ChildLevel", childType.Level.ToString())
                .WithData("ParentLevel", parentType.Level.ToString());
        }
    }
}
