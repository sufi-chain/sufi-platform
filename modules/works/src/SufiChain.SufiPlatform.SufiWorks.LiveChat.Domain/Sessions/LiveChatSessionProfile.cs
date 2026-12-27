using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

/// <summary>
/// LiveChat session profile. Stores only the operator/AI control plane for a Chat
/// session — never message content. The referenced <see cref="ChatSessionId"/> points
/// at the Chat-owned session aggregate; no Chat tables are duplicated here.
/// </summary>
/// <remarks>
/// Handoff transitions are guarded on this aggregate (single source of truth for
/// invariants). <c>LiveChatHandoffManager</c> is the only sanctioned caller and
/// additionally writes <see cref="LiveChatHandoffAudit"/> rows and ETOs.
/// </remarks>
public class LiveChatSessionProfile : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    /// <summary>Reference to the Chat-owned session (not stored/duplicated here).</summary>
    public Guid ChatSessionId { get; protected set; }

    public Guid InboxId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    /// <summary>True when the visitor is anonymous (strictest guard tier applies).</summary>
    public bool IsAnonymous { get; protected set; }

    public string? VisitorDisplayName { get; protected set; }

    public HandoffMode HandoffMode { get; protected set; }

    public Guid? AssignedOperatorId { get; protected set; }

    public Guid? AiWorkspaceId { get; protected set; }

    public DateTime? LastHandoffAt { get; protected set; }

    public DateTime? FirstResponseAt { get; protected set; }

    public DateTime? ClosedAt { get; protected set; }

    /// <summary>Visitor score after close. Null until the visitor submits. 1 through 5.</summary>
    public int? VisitorRating { get; protected set; }

    /// <summary>Optional visitor comment stored with <see cref="VisitorRating"/>.</summary>
    public string? VisitorRatingComment { get; protected set; }

    /// <summary>Queue enqueue time; cleared once an operator or AI takes the session.</summary>
    public DateTime? QueuedAt { get; protected set; }

    /// <summary>
    /// Last visitor/operator/AI activity timestamp, used by the idle-sweep worker to
    /// auto-close abandoned sessions. Stamped at creation, on every handoff transition,
    /// and on every message send. Terminal close makes further stamps no-ops.
    /// </summary>
    public DateTime? LastActivityAt { get; protected set; }

    /// <summary>Completed HelpDesk ticket-intake draft bound to this chat before the session started.</summary>
    public Guid? TicketIntakeDraftId { get; protected set; }

    public virtual ICollection<LiveChatHandoffAudit> HandoffAudits { get; protected set; } = new List<LiveChatHandoffAudit>();

    protected LiveChatSessionProfile()
    {
    }

    /// <summary>
    /// Raises a distributed event on behalf of this aggregate. Exposed so the
    /// sanctioned <see cref="Services.LiveChatHandoffManager"/> domain service can
    /// emit transition ETOs through the aggregate root (the ABP outbox pattern),
    /// since <c>AddDistributedEvent</c> itself is protected on the base class.
    /// </summary>
    public virtual void SetTicketIntakeDraft(Guid draftId)
    {
        if (draftId == Guid.Empty)
        {
            throw new BusinessException(LiveChatErrorCodes.TicketIntakeRequired);
        }

        TicketIntakeDraftId = draftId;
    }

    public virtual void AddHandoffDistributedEvent(object eto)
    {
        AddDistributedEvent(eto);
    }

    public LiveChatSessionProfile(
        Guid id,
        Guid chatSessionId,
        Guid inboxId,
        Guid projectId,
        bool isAnonymous,
        string? visitorDisplayName,
        Guid? tenantId,
        HandoffMode initialMode = HandoffMode.Waiting)
        : base(id)
    {
        ChatSessionId = chatSessionId;
        InboxId = inboxId;
        ProjectId = projectId;
        IsAnonymous = isAnonymous;
        VisitorDisplayName = visitorDisplayName;
        TenantId = tenantId;
        HandoffMode = initialMode;
        QueuedAt = initialMode == HandoffMode.Waiting ? DateTime.UtcNow : null;
        LastActivityAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Keeps the language tag only (for example <c>fa-IR</c> becomes <c>fa</c>) so the
    /// stored value is stable and safe to hand to a culture lookup. Returns null when the
    /// input is empty or not a usable tag.
    /// </summary>
    public static string? NormalizeCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return null;
        }

        var trimmed = culture.Trim();
        var separator = trimmed.IndexOfAny(['-', '_']);
        var language = separator > 0 ? trimmed[..separator] : trimmed;

        if (language.Length is < 2 or > 8)
        {
            return null;
        }

        foreach (var character in language)
        {
            if (!char.IsLetter(character))
            {
                return null;
            }
        }

        return language.ToLowerInvariant();
    }

    public bool IsClosed => HandoffMode == HandoffMode.Waiting && ClosedAt != null;

    /// <summary>
    /// Records the first operator/AI activity timestamp (first-response SLA).
    /// Idempotent: only the first call sets the value.
    /// </summary>
    public virtual void RecordFirstResponse(DateTime occurredAt)
    {
        FirstResponseAt ??= occurredAt;
    }

    /// <summary>
    /// Stamps the last activity timestamp. Called at creation, on every handoff
    /// transition, and on every message send so the idle-sweep worker can detect
    /// abandoned sessions. Overwrites while open; a closed session is never mutated.
    /// </summary>
    public virtual void RecordActivity(DateTime occurredAt)
    {
        if (ClosedAt != null)
        {
            return;
        }

        LastActivityAt = occurredAt;
    }

    /// <summary>
    /// Guarded transition to <see cref="HandoffMode.Operator"/>.
   /// Requires a non-empty operator id; clears any AI workspace (mutual exclusivity).
   /// </summary>
   public virtual void AssignToOperator(Guid operatorUserId, LiveChatHandoffReason reason, DateTime occurredAt)
   {
       EnsureNotClosed();
       if (operatorUserId == Guid.Empty)
       {
           throw new BusinessException(LiveChatErrorCodes.OperatorNotAvailable);
       }

       HandoffMode = HandoffMode.Operator;
       AssignedOperatorId = operatorUserId;
       AiWorkspaceId = null;
       QueuedAt = null;
       LastHandoffAt = occurredAt;
       RecordActivity(occurredAt);
       RecordFirstResponse(occurredAt);
   }

    /// <summary>
    /// Guarded transition to <see cref="HandoffMode.Ai"/>.
   /// Requires an AI workspace id; clears the assigned operator (mutual exclusivity).
   /// </summary>
   public virtual void GiveToAi(Guid aiWorkspaceId, LiveChatHandoffReason reason, DateTime occurredAt)
   {
       EnsureNotClosed();
       if (aiWorkspaceId == Guid.Empty)
       {
           throw new BusinessException(LiveChatErrorCodes.AiNotConfigured);
       }

       HandoffMode = HandoffMode.Ai;
       AiWorkspaceId = aiWorkspaceId;
       AssignedOperatorId = null;
       QueuedAt = null;
       LastHandoffAt = occurredAt;
       RecordActivity(occurredAt);
       RecordFirstResponse(occurredAt);
   }

    /// <summary>
    /// Guarded transition back to <see cref="HandoffMode.Waiting"/> (queue).
   /// Clears both operator and AI control.
   /// </summary>
   public virtual void ReturnToWaiting(LiveChatHandoffReason reason, DateTime occurredAt)
   {
       EnsureNotClosed();
       HandoffMode = HandoffMode.Waiting;
       AssignedOperatorId = null;
       AiWorkspaceId = null;
       QueuedAt ??= occurredAt;
       LastHandoffAt = occurredAt;
       RecordActivity(occurredAt);
   }

   /// <summary>
   /// Closes the session. Terminal — no further transitions are permitted.
   /// </summary>
   public virtual void Close(DateTime occurredAt)
   {
       EnsureNotClosed();
       HandoffMode = HandoffMode.Waiting; // canonical "no active owner" state
       AssignedOperatorId = null;
       AiWorkspaceId = null;
       QueuedAt = null;
       ClosedAt = occurredAt;
       LastHandoffAt = occurredAt;
       LastActivityAt = occurredAt;
   }

    /// <summary>
    /// Stores the visitor's post-close rating. Allowed only after close, and only for a score of 1 through 5.
    /// </summary>
    public virtual void RecordVisitorRating(int rating, string? comment)
    {
        if (ClosedAt == null)
        {
            throw new BusinessException(LiveChatErrorCodes.RatingNotAllowed);
        }

        if (rating is < 1 or > 5)
        {
            throw new BusinessException(LiveChatErrorCodes.RatingOutOfRange);
        }

        var trimmed = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (trimmed != null && trimmed.Length > LiveChatConsts.MaxVisitorRatingCommentLength)
        {
            trimmed = trimmed[..LiveChatConsts.MaxVisitorRatingCommentLength];
        }

        VisitorRating = rating;
        VisitorRatingComment = trimmed;
    }

    protected virtual void EnsureNotClosed()
    {
        if (ClosedAt != null)
        {
            throw new BusinessException(LiveChatErrorCodes.SessionAlreadyClosed);
        }
    }
}
