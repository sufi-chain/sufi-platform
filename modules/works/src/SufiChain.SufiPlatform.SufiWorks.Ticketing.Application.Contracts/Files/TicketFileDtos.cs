using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

/// <summary>
/// Composer pending upload (before the comment exists) — same flow as chat inbox attach.
/// </summary>
public class TicketComposerUploadInput
{
    [Required]
    public Guid TicketId { get; set; }

    [Required]
    [StringLength(TicketingConsts.MaxAttachmentFileNameLength)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [StringLength(TicketingConsts.MaxAttachmentMimeTypeLength)]
    public string MimeType { get; set; } = string.Empty;

    [Required]
    public byte[] Content { get; set; } = [];
}

public class TicketPendingAttachmentDto
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string MimeType { get; set; } = string.Empty;
}

public class TicketFileUploadInput
{
    [Required]
    public Guid TicketId { get; set; }

    [Required]
    public Guid CommentId { get; set; }

    [Required]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public byte[] Content { get; set; } = [];

    [Required]
    public string MimeType { get; set; } = string.Empty;

    public string? Alt { get; set; }
}

/// <summary>
/// Links an already-uploaded FileManager item to a ticket comment.
/// Accepts a pending ticket upload, or a HelpDesk project file already stored on the private ticket structure.
/// </summary>
public class TicketFileAttachExistingInput
{
    [Required]
    public Guid TicketId { get; set; }

    [Required]
    public Guid CommentId { get; set; }

    [Required]
    public Guid FileId { get; set; }
}

public class TicketCommentAttachmentDto
{
    public Guid FileId { get; set; }
    public Guid CommentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string MimeType { get; set; } = string.Empty;
    public DateTime AttachedAt { get; set; }
    public string? Url { get; set; }
}
