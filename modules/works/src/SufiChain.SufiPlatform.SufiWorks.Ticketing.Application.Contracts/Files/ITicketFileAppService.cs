using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

public interface ITicketFileAppService : IApplicationService
{
    /// <summary>
    /// Uploads a file for a ticket comment draft (no comment id yet). Used by admin and portal composers.
    /// </summary>
    Task<TicketPendingAttachmentDto> UploadPendingAsync(TicketComposerUploadInput input);

    Task<TicketCommentAttachmentDto> UploadAsync(TicketFileUploadInput input);

    /// <summary>
    /// Links an already-uploaded FileManager file to a comment.
    /// Accepts a pending ticket upload, or a HelpDesk project file on the private ticket structure.
    /// </summary>
    Task<TicketCommentAttachmentDto> AttachExistingAsync(TicketFileAttachExistingInput input);

    Task<TicketCommentAttachmentDto> GetAsync(Guid fileId);

    Task DeleteAsync(Guid ticketId, Guid commentId, Guid fileId);
}
