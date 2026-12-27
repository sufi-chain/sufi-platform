using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

/// <summary>
/// Board position change (rank or column), including a status transition that moves a card.
/// Publish it through <c>ITicketMovedPublisher</c>. A status transition and a drag
/// in the same unit of work merge into one event there. A status change also
/// publishes <see cref="TicketStatusChangedEto"/>.
/// </summary>
[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.TicketMoved")]
public class TicketMovedEto : TicketEto
{
    public Guid? BoardId { get; set; }

    public string? FromRank { get; set; }

    public string? ToRank { get; set; }

    public Guid? PreviousWorkflowStatusId { get; set; }

    /// <summary>True when the ticket's project replaced <see cref="PreviousProjectId"/>.</summary>
    public bool LeftProject { get; set; }

    /// <summary>Project the ticket left. Null is the no-project board.</summary>
    public Guid? PreviousProjectId { get; set; }
}
