using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public class TicketAttachmentDto
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string MimeType { get; set; } = string.Empty;
    public DateTime AttachedAt { get; set; }
    public string? Url { get; set; }
}

public class TicketCommentDto : FullAuditedEntityDto<Guid>
{
    public Guid TicketId { get; set; }
    public HelpDeskMessageSenderKind SenderKind { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool IsInternalNote { get; set; }
    public Guid? AuthorUserId { get; set; }
    public List<TicketAttachmentDto> Attachments { get; set; } = new();
}

public class TicketDto : FullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid? RequesterUserId { get; set; }
    public string? RequesterName { get; set; }
    public string? RequesterContact { get; set; }
    public Guid WorkflowStatusId { get; set; }

    /// <summary>Lexicographic board order. Null until the board assigns a rank.</summary>
    public string? BoardRank { get; set; }

    public string WorkflowStatusName { get; set; } = string.Empty;
    public string WorkflowStatusColor { get; set; } = string.Empty;
    public string PortalLabel { get; set; } = string.Empty;
    public bool PausesSla { get; set; }
    public bool StopsSla { get; set; }
    public bool IsFinal { get; set; }
    public bool IsCancelled { get; set; }
    public bool IsInitial { get; set; }
    public TicketPriority Priority { get; set; }
    public TicketChannelOrigin ChannelOrigin { get; set; }
    public Guid? ProjectId { get; set; }

    public Guid? IssueTypeId { get; set; }

    public string? IssueTypeKey { get; set; }

    public string? IssueTypeName { get; set; }

    public string? IssueTypeIcon { get; set; }

    public string? IssueTypeColor { get; set; }

    public Guid? ParentTicketId { get; set; }

    public string? ParentTicketNumber { get; set; }

    public string? CustomFieldFormKey { get; set; }

    public List<TicketCustomFieldValueDto> CustomFields { get; set; } = new();

    public Guid? SprintId { get; set; }
    public decimal? StoryPoints { get; set; }
    public int? OriginalEstimateMinutes { get; set; }
    /// <summary>Name of the ticket's HelpDesk project, so agents and QA can see which RAG project applies (#341). Filled by GetAsync.</summary>
    public string? ProjectName { get; set; }
    public Guid? CategoryId { get; set; }
    public string? IntakeCategoryName { get; set; }
    public Guid? OrganizationUnitId { get; set; }

    /// <summary>Display name of the organization unit the ticket was routed to.</summary>
    public string? OrganizationUnitName { get; set; }
    public Guid? IntakeOrganizationUnitId { get; set; }
    public string? IntakeOrganizationUnitName { get; set; }
    public Guid? IntakeFormDefinitionId { get; set; }
    public Guid? IntakeFormRecordId { get; set; }
    public List<TicketIntakeAnswerLineDto> IntakeAnswers { get; set; } = new();
    public Guid? WorkQueueId { get; set; }
    public Guid? AssignedAgentId { get; set; }
    public string? AssignedAgentName { get; set; }
    public Guid? PrimaryChatSessionId { get; set; }

    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
    public DateTime? FirstRespondedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public TicketSlaStatus SlaStatus { get; set; }

    public bool IsWaiting { get; set; }
    public bool IsTerminal { get; set; }

    public int? RemainingEstimateMinutes { get; set; }

    public int TimeSpentMinutes { get; set; }

    /// <summary>Paid or Refunded when a linked invoice reached that state. Null when the ticket is unpaid. The invoice id is not on this DTO.</summary>
    public string? PaymentState { get; set; }

    public List<TicketCommentDto> Comments { get; set; } = new();
}

public class TicketIntakeAnswerLineDto
{
    public string Label { get; set; } = string.Empty;

    public string? Text { get; set; }
}

public class TicketListDto : EntityDto<Guid>
{
    public string Number { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public Guid WorkflowStatusId { get; set; }

    /// <summary>Lexicographic board order. Null until the board assigns a rank.</summary>
    public string? BoardRank { get; set; }

    public string WorkflowStatusName { get; set; } = string.Empty;
    public string WorkflowStatusColor { get; set; } = string.Empty;
    public string PortalLabel { get; set; } = string.Empty;
    public bool PausesSla { get; set; }
    public bool StopsSla { get; set; }
    public bool IsFinal { get; set; }
    public bool IsCancelled { get; set; }
    public bool IsWaiting { get; set; }
    public bool IsTerminal { get; set; }
    public TicketPriority Priority { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public Guid? WorkQueueId { get; set; }
    public Guid? AssignedAgentId { get; set; }

    public string? AssignedAgentName { get; set; }

    public Guid? RequesterUserId { get; set; }
    public TicketSlaStatus SlaStatus { get; set; }
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
    public DateTime CreationTime { get; set; }

    public Guid? ProjectId { get; set; }

    public Guid? IssueTypeId { get; set; }

    public string? IssueTypeName { get; set; }

    public string? IssueTypeColor { get; set; }

    public Guid? ParentTicketId { get; set; }

    public Guid? SprintId { get; set; }

    public decimal? StoryPoints { get; set; }

    public int? OriginalEstimateMinutes { get; set; }

    /// <summary>Paid or Refunded when a linked invoice reached that state. Null when the ticket is unpaid.</summary>
    public string? PaymentState { get; set; }

    /// <summary>Project name for this page. Null when the ticket has no project or the project was removed.</summary>
    public string? ProjectName { get; set; }

    /// <summary>True when <see cref="ProjectId"/> is set and that project is no longer in the tenant.</summary>
    public bool ProjectMissing { get; set; }
}

public class TicketProjectFilterOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class TicketProjectFilterOptionsDto
{
    /// <summary>True when the caller may see tickets that have no project. Restricted agents do not.</summary>
    public bool AllowNoProject { get; set; }

    public List<TicketProjectFilterOptionDto> Projects { get; set; } = new();
}
