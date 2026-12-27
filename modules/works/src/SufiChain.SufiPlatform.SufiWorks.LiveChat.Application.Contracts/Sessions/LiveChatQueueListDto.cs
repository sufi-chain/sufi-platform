using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

/// <summary>
/// Derived queue entry surfaced to the operator console. Projected from a
/// <c>LiveChatSessionProfile</c>; the queue is never materialized as its own table.
/// </summary>
public class LiveChatQueueListDto : EntityDto<Guid>
{
    public Guid ChatSessionId { get; set; }
    public Guid InboxId { get; set; }
    public Guid ProjectId { get; set; }
    public HandoffMode HandoffMode { get; set; }
    public Guid? AssignedOperatorId { get; set; }
    public string? VisitorDisplayName { get; set; }
    public bool IsAnonymous { get; set; }
    public DateTime? QueuedAt { get; set; }

    /// <summary>Seconds the session has spent waiting (null when not waiting).</summary>
    public int? WaitingSeconds { get; set; }

    /// <summary>True when waiting longer than the configured warning threshold.</summary>
    public bool IsAwaitingWarning { get; set; }
}
