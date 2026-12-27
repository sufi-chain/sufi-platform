using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public interface ITicketCommentAppService : IApplicationService
{
    Task<TicketCommentDto> AddReplyAsync(Guid ticketId, AddCommentInput input);
    Task<TicketCommentDto> AddInternalNoteAsync(Guid ticketId, AddCommentInput input);
    Task<List<TicketCommentDto>> GetListAsync(Guid ticketId);
    Task DeleteAttachmentAsync(Guid ticketId, Guid commentId, Guid fileId);
}
