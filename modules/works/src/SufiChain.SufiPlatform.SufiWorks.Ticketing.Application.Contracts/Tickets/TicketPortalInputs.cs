using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// End-user (portal) ticket list query. Only requester-visible filters;
/// agent/routing/SLA filters are intentionally excluded.
/// </summary>
public class GetMyTicketsInput : PagedAndSortedResultRequestDto
{
    public Guid[]? WorkflowStatusIds { get; set; }
    public string? Keyword { get; set; }
}

/// <summary>
/// Minimal end-user ticket creation input. Priority defaults to Normal and is
/// not selectable; project/category are assigned by backend routing.
/// </summary>
public class CreateMyTicketInput
{
    [Required]
    [StringLength(TicketingConsts.MaxSubjectLength)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(TicketingConsts.MaxDescriptionLength)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Completed intake draft. The draft's project is stored on the ticket.</summary>
    public Guid? IntakeDraftId { get; set; }

    /// <summary>Set when the requester picked a project. Intake is required only for that project.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>
    /// Files chosen on the create form. They are stored in the same unit of work as the ticket.
    /// </summary>
    public List<CreateMyTicketAttachmentInput> Attachments { get; set; } = new();
}

/// <summary>One file queued on the portal create form, before a ticket id exists.</summary>
public class CreateMyTicketAttachmentInput
{
    [Required]
    [StringLength(TicketingConsts.MaxAttachmentFileNameLength)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [StringLength(TicketingConsts.MaxAttachmentMimeTypeLength)]
    public string MimeType { get; set; } = string.Empty;

    [Required]
    public byte[] Content { get; set; } = [];
}
