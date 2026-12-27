using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

public class LiveChatSessionDto : EntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public Guid ChatSessionId { get; set; }
    public Guid InboxId { get; set; }
    public Guid ProjectId { get; set; }
    public bool IsAnonymous { get; set; }
    public string? VisitorDisplayName { get; set; }

    /// <summary>CRM contact linked via invitation or pre-chat form (visitor-safe).</summary>
    public Guid? ContactId { get; set; }
    public string? ContactPhoneNumber { get; set; }
    public string? ContactFirstName { get; set; }
    public string? ContactSurname { get; set; }
    public bool ContactIsOnboarded { get; set; }

    public HandoffMode HandoffMode { get; set; }
    public Guid? AssignedOperatorId { get; set; }
    public Guid? AiWorkspaceId { get; set; }

    /// <summary>Display-only label resolved from <see cref="AiWorkspaceId"/> at read time.</summary>
    public string? AiWorkspaceDisplayName { get; set; }
    public DateTime? LastHandoffAt { get; set; }
    public DateTime? FirstResponseAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int? VisitorRating { get; set; }
    public string? VisitorRatingComment { get; set; }
    public DateTime? QueuedAt { get; set; }

    public DateTime CreationTime { get; set; }
    public Guid? CreatorId { get; set; }
    public DateTime? LastModificationTime { get; set; }
    public Guid? LastModifierId { get; set; }

    public List<LiveChatHandoffAuditDto> HandoffAudits { get; set; } = new();

    /// <summary>Language the visitor picked, when the language step ran.</summary>
    public string? VisitorLanguage { get; set; }

    /// <summary>SufiForms submission linked to this conversation.</summary>
    public Guid? FormRecordId { get; set; }

    /// <summary>Intake answers stored for the agent. Empty when this session has no intake.</summary>
    public List<LiveChatIntakeAnswerDto> IntakeAnswers { get; set; } = new();
}

public class LiveChatIntakeAnswerDto
{
    public string FieldKey { get; set; } = string.Empty;

    public string? Value { get; set; }
}

public class LiveChatSessionListDto : EntityDto<Guid>
{
    public Guid ChatSessionId { get; set; }
    public Guid InboxId { get; set; }
    public Guid ProjectId { get; set; }
    public string? VisitorDisplayName { get; set; }
    public bool IsAnonymous { get; set; }
    public HandoffMode HandoffMode { get; set; }
    public Guid? AssignedOperatorId { get; set; }
    public DateTime? QueuedAt { get; set; }
    public DateTime? FirstResponseAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int? VisitorRating { get; set; }
    public string? VisitorRatingComment { get; set; }
    public DateTime CreationTime { get; set; }
}

public class LiveChatHandoffAuditDto : ExtensibleEntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public Guid SessionProfileId { get; set; }
    public HandoffMode FromMode { get; set; }
    public HandoffMode ToMode { get; set; }
    public LiveChatHandoffReason Reason { get; set; }
    public Guid? ActorUserId { get; set; }
    public DateTime OccurredAt { get; set; }
}
