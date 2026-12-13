namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

/// <summary>
/// A child-ticket grouping supplied by issue types and parent links.
/// Lane L-C1 replaces <see cref="NullTicketEpicMembershipSource"/> when that link exists.
/// </summary>
public sealed class TicketEpicMembership
{
    public Guid EpicTicketId { get; init; }

    public string EpicSubject { get; init; } = string.Empty;

    public IReadOnlyList<Guid> ChildTicketIds { get; init; } = [];
}
