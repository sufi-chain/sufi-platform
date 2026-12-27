using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Metadata for a file attached to a ticket comment. Bytes live in FileManager;
/// the ticket aggregate stores only the file id and display metadata.
/// </summary>
public class TicketCommentAttachment : Entity<Guid>
{
    public Guid CommentId { get; protected set; }
    public Guid FileId => Id;
    public string FileName { get; protected set; } = string.Empty;
    public long FileSize { get; protected set; }
    public string MimeType { get; protected set; } = string.Empty;
    public DateTime AttachedAt { get; protected set; }

    protected TicketCommentAttachment()
    {
    }

    public TicketCommentAttachment(Guid commentId, Guid fileId, string fileName, long fileSize, string mimeType, DateTime attachedAt)
        : base(fileId)
    {
        if (fileSize < 0)
        {
            throw new BusinessException(TicketingErrorCodes.InvalidCommentAttachmentFileSize)
                .WithData("FileId", fileId)
                .WithData("FileSize", fileSize);
        }

        CommentId = commentId;
        FileName = Check.NotNullOrWhiteSpace(fileName, nameof(fileName), TicketingConsts.MaxAttachmentFileNameLength);
        FileSize = fileSize;
        MimeType = Check.NotNullOrWhiteSpace(mimeType, nameof(mimeType), TicketingConsts.MaxAttachmentMimeTypeLength);
        AttachedAt = attachedAt;
    }
}
