namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Fills card values owned by other lanes: due date, labels, issue-type icon, and story points.
/// </summary>
public interface ITicketBoardCardEnricher
{
    Task EnrichAsync(Guid projectId, IList<TicketBoardCardModelDto> cards, CancellationToken cancellationToken = default);
}
