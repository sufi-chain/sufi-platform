using SufiChain.SufiPlatform.SufiWorks;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// A public reply or internal note on a ticket. Owns its attachment metadata.
/// </summary>
public class TicketComment : FullAuditedEntity<Guid>
{
    public Guid TicketId { get; protected set; }
    public HelpDeskMessageSenderKind SenderKind { get; protected set; }
    public string Body { get; protected set; } = string.Empty;
    public bool IsInternalNote { get; protected set; }
    public Guid? AuthorUserId { get; protected set; }

    public virtual ICollection<TicketCommentAttachment> Attachments { get; protected set; } = new List<TicketCommentAttachment>();

    protected TicketComment()
    {
    }

    public TicketComment(
        Guid id,
        Guid ticketId,
        HelpDeskMessageSenderKind senderKind,
        string body,
        bool isInternalNote,
        Guid? authorUserId = null)
        : base(id)
    {
        TicketId = ticketId;
        SenderKind = senderKind;
        Body = Check.NotNullOrWhiteSpace(body, nameof(body), TicketingConsts.MaxCommentBodyLength);
        IsInternalNote = isInternalNote;
        AuthorUserId = authorUserId;
    }

    /// <param name="fileId">Stored file identifier.</param>
    /// <param name="fileName">Original file name.</param>
    /// <param name="fileSize">File size in bytes.</param>
    /// <param name="mimeType">Declared MIME type.</param>
    /// <param name="attachedAt">Attachment timestamp.</param>
    /// <param name="maxCount">Cap from <c>TicketingConsts.DefaultMaxCommentAttachmentCount</c> or settings.</param>
    public virtual TicketCommentAttachment AddAttachment(Guid fileId, string fileName, long fileSize, string mimeType, DateTime attachedAt, int maxCount)
    {
        if (Attachments.Any(x => x.FileId == fileId))
        {
            throw new BusinessException(TicketingErrorCodes.CommentAttachmentAlreadyExists)
                .WithData("CommentId", Id)
                .WithData("FileId", fileId);
        }

        if (Attachments.Count >= maxCount)
        {
            throw new BusinessException(TicketingErrorCodes.CommentAttachmentLimitExceeded)
                .WithData("CommentId", Id)
                .WithData("MaxCount", maxCount);
        }

        var attachment = new TicketCommentAttachment(Id, fileId, fileName, fileSize, mimeType, attachedAt);
        Attachments.Add(attachment);
        return attachment;
    }

    public virtual void RemoveAttachment(Guid fileId)
    {
        var attachment = Attachments.FirstOrDefault(x => x.FileId == fileId);
        if (attachment == null)
        {
            throw new BusinessException(TicketingErrorCodes.CommentAttachmentNotFound)
                .WithData("CommentId", Id)
                .WithData("FileId", fileId);
        }

        Attachments.Remove(attachment);
    }
}
