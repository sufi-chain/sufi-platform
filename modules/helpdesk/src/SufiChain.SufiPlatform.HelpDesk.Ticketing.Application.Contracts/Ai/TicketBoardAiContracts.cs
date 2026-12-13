namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

public class TicketBoardAiToolInput
{
    public Guid? ProjectId { get; set; }

    /// <summary>
    /// Optional board id. The default source records it and still reads the project's open tickets.
    /// A board implementation can replace <see cref="ITicketBoardAiSnapshotSource"/> and filter to that board.
    /// </summary>
    public Guid? BoardId { get; set; }

    public int StuckAfterDays { get; set; } = 7;
}

public class TicketBoardAiCard
{
    public Guid TicketId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string StatusKey { get; set; } = string.Empty;
    public Guid? AssigneeId { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime? DueAt { get; set; }
}

public class TicketBoardAiSnapshot
{
    public Guid? ProjectId { get; set; }
    public Guid? BoardId { get; set; }
    public List<TicketBoardAiCard> Cards { get; set; } = new();
}

public interface ITicketBoardAiSnapshotSource
{
    Task<TicketBoardAiSnapshot> GetAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default);
}

public class TicketBoardAiSummaryDto
{
    public bool Available { get; set; }
    public string? UnavailableReasonCode { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? BoardId { get; set; }
    public int CardCount { get; set; }
    public int OverdueCount { get; set; }
    public int StuckCount { get; set; }
    public int UnassignedCount { get; set; }
    public List<TicketBoardAiStatusCountDto> ByStatus { get; set; } = new();
}

public class TicketBoardAiStatusCountDto
{
    public string StatusKey { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class TicketBoardAiAttentionDto
{
    public bool Available { get; set; }
    public string? UnavailableReasonCode { get; set; }
    public List<TicketBoardAiAttentionCardDto> Overdue { get; set; } = new();
    public List<TicketBoardAiAttentionCardDto> Stuck { get; set; } = new();
}

public class TicketBoardAiAttentionCardDto
{
    public Guid TicketId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string StatusKey { get; set; } = string.Empty;
    public Guid? AssigneeId { get; set; }
    public DateTime? DueAt { get; set; }
    public DateTime OpenedAt { get; set; }
}

public class TicketBoardAiRebalanceDto
{
    public bool Available { get; set; }
    public string? UnavailableReasonCode { get; set; }
    public List<TicketBoardAiRebalanceMoveDto> Moves { get; set; } = new();
}

public class TicketBoardAiRebalanceMoveDto
{
    public Guid TicketId { get; set; }
    public string Number { get; set; } = string.Empty;
    public Guid? FromAssigneeId { get; set; }
    public Guid? ToAssigneeId { get; set; }
    public int FromCount { get; set; }
    public int ToCount { get; set; }
}
