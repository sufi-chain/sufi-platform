using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public interface ITicketIssueLinkAppService : IApplicationService
{
    Task<List<TicketIssueLinkDto>> GetListAsync(Guid ticketId);

    Task<List<TicketIssueLinkTypeDto>> GetTypesAsync();

    Task<List<TicketIssueLinkCandidateDto>> SearchAsync(SearchTicketIssueLinksInput input);

    Task<List<TicketIssueLinkDto>> AddAsync(AddTicketIssueLinkInput input);

    Task<List<TicketIssueLinkDto>> RemoveAsync(Guid linkId);

    Task<TicketIssueLinkTypeDto> CreateTypeAsync(CreateTicketIssueLinkTypeInput input);

    Task DeleteTypeAsync(Guid id);
}
