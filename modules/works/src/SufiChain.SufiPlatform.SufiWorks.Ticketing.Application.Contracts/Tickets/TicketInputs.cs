using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public class CreateTicketInput
{
    [Required]
    [StringLength(TicketingConsts.MaxSubjectLength)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(TicketingConsts.MaxDescriptionLength)]
    public string Description { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; } = TicketPriority.Normal;

    public Guid? RequesterUserId { get; set; }
    public string? RequesterContact { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? PrimaryChatSessionId { get; set; }
    public TicketChannelOrigin ChannelOrigin { get; set; } = TicketChannelOrigin.Web;

    /// <summary>Completed intake draft. Required when the project has an active intake.</summary>
    public Guid? IntakeDraftId { get; set; }

    /// <summary>Optional assignee. Applied through the same manual assign path as the ticket page.</summary>
    public Guid? AssignedAgentId { get; set; }

    public Guid? IssueTypeId { get; set; }

    public Guid? ParentTicketId { get; set; }

    public List<TicketCustomFieldInput> CustomFields { get; set; } = new();
}

public class UpdateTicketInput
{
    [Required]
    [StringLength(TicketingConsts.MaxSubjectLength)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(TicketingConsts.MaxDescriptionLength)]
    public string Description { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }

    public bool SetIssueType { get; set; }

    public Guid? IssueTypeId { get; set; }

    public bool SetParent { get; set; }

    public Guid? ParentTicketId { get; set; }

    public bool SetCustomFields { get; set; }

    public List<TicketCustomFieldInput> CustomFields { get; set; } = new();
}

public class CreateTicketFromChatInput
{
    [Required]
    public Guid PrimaryChatSessionId { get; set; }

    [Required]
    [StringLength(TicketingConsts.MaxSubjectLength)]
    public string Subject { get; set; } = string.Empty;

    [StringLength(TicketingConsts.MaxDescriptionLength)]
    public string? Description { get; set; }

    public Guid? RequesterUserId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;

    /// <summary>Draft bound to this chat session. Empty keeps today's create-from-chat flow.</summary>
    public Guid? IntakeDraftId { get; set; }
}

public class AddCommentInput
{
    [Required]
    [StringLength(TicketingConsts.MaxCommentBodyLength)]
    public string Body { get; set; } = string.Empty;

    public bool IsInternalNote { get; set; }

    /// <summary>
    /// FileManager ids already uploaded via the composer (attach-on-send, chat inbox pattern).
    /// </summary>
    public List<Guid> AttachmentFileIds { get; set; } = new();

    /// <summary>
    /// Metadata from the upload that just completed. The reply uses this when the
    /// file row is not visible on the ticket's database connection.
    /// </summary>
    public List<TicketPendingAttachmentDto> KnownAttachments { get; set; } = new();
}

public class ResolveTicketInput
{
    [StringLength(TicketingConsts.MaxDescriptionLength)]
    public string ResolutionNote { get; set; } = string.Empty;
}

public class ReferToOuInput
{
    [Required]
    public Guid TargetOrganizationUnitId { get; set; }

    [StringLength(TicketingConsts.MaxDescriptionLength)]
    public string Reason { get; set; } = string.Empty;
}

public class TicketAgentOptionDto
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;
}
