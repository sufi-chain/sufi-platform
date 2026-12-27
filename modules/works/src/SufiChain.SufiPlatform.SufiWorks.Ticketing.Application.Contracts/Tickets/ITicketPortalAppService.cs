using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Portal (end-user / requester) ticket operations. All reads and replies are
/// scoped to tickets owned by the current user (<c>RequesterUserId == CurrentUser.Id</c>).
/// No admin actions (assign/claim/escalate/internal notes) are exposed.
/// </summary>
public interface ITicketPortalAppService : IApplicationService
{
    Task<TicketDto> GetMyAsync(Guid id);
    Task<PagedResultDto<TicketListDto>> GetMyListAsync(GetMyTicketsInput input);
    Task<TicketDto> CreateAsync(CreateMyTicketInput input);
    Task<TicketCommentDto> ReplyAsync(Guid id, AddCommentInput input);
}
