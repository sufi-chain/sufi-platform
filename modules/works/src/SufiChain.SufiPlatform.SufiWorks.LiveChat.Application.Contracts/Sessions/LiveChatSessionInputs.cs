using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

public class GetLiveChatSessionsInput : PagedAndSortedResultRequestDto
{
    public Guid? ProjectId { get; set; }
    public Guid? InboxId { get; set; }
    public HandoffMode? HandoffMode { get; set; }
    public Guid? AssignedOperatorId { get; set; }
    public bool? IsAnonymous { get; set; }
    /// <summary>When true, returns only active (non-closed) sessions.</summary>
    public bool? ActiveOnly { get; set; }

    /// <summary>When true, returns only closed sessions, including any stored rating.</summary>
    public bool? ClosedOnly { get; set; }
}

public class GetWaitingQueueInput : PagedResultRequestDto
{
    public Guid? InboxId { get; set; }
    /// <summary>Minutes before a waiting session is flagged <see cref="LiveChatQueueListDto.IsAwaitingWarning"/>.</summary>
    public int WaitWarnMinutes { get; set; } = LiveChatConsts.DefaultQueueWaitWarnMinutes;
}

public class TransferToOperatorInput
{
    public Guid OperatorUserId { get; set; }
}

public class TransferToAiInput
{
    /// <summary>When null or empty, resolves from inbox/project hooshvare binding.</summary>
    public Guid? WorkspaceId { get; set; }
}

public class SendOperatorReplyInput
{
    public string Body { get; set; } = string.Empty;

    public List<Guid> AttachmentFileIds { get; set; } = new();

    public ChatMessageMetadataModel? Metadata { get; set; }

    /// <summary>When true, persists as an operator-only internal note (not sent to the visitor).</summary>
    public bool IsInternal { get; set; }
}


/// <summary>
/// Closes stale (idle) open sessions in bulk. Used by both the periodic sweep worker
/// (default cutoffs derived from <see cref="LiveChatConsts"/>) and the admin
/// "close open sessions" action (cutoffs set to <see cref="DateTime.MaxValue"/> to
/// close everything still open). Null cutoffs default to the configured idle thresholds.
/// </summary>
public class CloseStaleSessionsInput
{
    /// <summary>
    /// Sessions in <see cref="HandoffMode.Waiting"/> whose last activity is older than
    /// this UTC instant are closed. Null defaults to
    /// <see cref="LiveChatConsts.DefaultWaitingIdleCloseMinutes"/> ago. <see cref="DateTime.MaxValue"/>
    /// matches every open session (admin bulk-close-all).
    /// </summary>
    public DateTime? WaitingIdleSinceUtc { get; set; }

    /// <summary>
    /// Active (Operator/AI) sessions whose last activity is older than this UTC instant
    /// are closed. Null defaults to <see cref="LiveChatConsts.DefaultActiveIdleCloseHours"/>
    /// ago. <see cref="DateTime.MaxValue"/> matches every open session (admin bulk-close-all).
    /// </summary>
    public DateTime? ActiveIdleSinceUtc { get; set; }

    /// <summary>Upper bound on sessions closed per call. Defaults to <see cref="LiveChatConsts.SweepMaxResultCount"/>.</summary>
    public int MaxResultCount { get; set; } = LiveChatConsts.SweepMaxResultCount;
}

/// <summary>
/// Result of a bulk stale-session close operation. <see cref="ClosedCount"/> is the number
/// of sessions actually transitioned to closed in this call.
/// </summary>
public class CloseStaleSessionsResultDto
{
    public int ClosedCount { get; set; }
}

/// <summary>
/// Admin bulk-close input for the operator console. When <see cref="CloseAllOpen"/> is true
/// every still-open session is closed regardless of age; otherwise only sessions older than
/// <see cref="OlderThanUtc"/> are closed. Resolved into a <see cref="CloseStaleSessionsInput"/>
/// server-side.
/// </summary>
public class BulkCloseSessionsInput
{
    /// <summary>When true, ignores <see cref="OlderThanUtc"/> and closes every open session.</summary>
    public bool CloseAllOpen { get; set; }

    /// <summary>Optional UTC cutoff; only sessions idle since before this instant are closed.</summary>
    public DateTime? OlderThanUtc { get; set; }

    public int MaxResultCount { get; set; } = 500;
}
