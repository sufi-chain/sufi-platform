using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;

/// <summary>
/// Derived queue entry projected from a <see cref="LiveChatSessionProfile"/>.
/// The queue is never materialized as its own table.
/// </summary>
public sealed record LiveChatQueueItem
{
    public required Guid SessionProfileId { get; init; }
    public required Guid ChatSessionId { get; init; }
    public required Guid InboxId { get; init; }
    public required Guid ProjectId { get; init; }
    public required HandoffMode HandoffMode { get; init; }
    public Guid? AssignedOperatorId { get; init; }
    public string? VisitorDisplayName { get; init; }
    public bool IsAnonymous { get; init; }
    public DateTime? QueuedAt { get; init; }

    /// <summary>Seconds the session has spent waiting (null when not waiting).</summary>
    public int? WaitingSeconds { get; init; }

    /// <summary>True when waiting longer than the configured warning threshold.</summary>
    public bool IsAwaitingWarning { get; init; }
}
