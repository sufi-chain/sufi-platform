using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public interface ITicketBoardCardLayoutAppService : IApplicationService
{
    Task<List<TicketBoardCardLayoutDto>> GetListAsync(Guid projectId);

    Task<TicketBoardCardLayoutDto> GetAsync(Guid id);

    Task<TicketBoardCardLayoutDto> GetByBoardAsync(Guid boardId);

    Task<TicketBoardCardLayoutDto> GetOrCreateAsync(GetOrCreateTicketBoardCardLayoutInput input);

    Task<TicketBoardCardLayoutDto> CreateAsync(CreateTicketBoardCardLayoutInput input);

    Task<TicketBoardCardLayoutDto> UpdateAsync(Guid id, UpdateTicketBoardCardLayoutInput input);

    Task DeleteAsync(Guid id);

    Task<TicketBoardCardsDto> GetCardsAsync(GetTicketBoardCardsInput input);

    Task<List<TicketCardCustomFieldDefinitionDto>> GetCustomFieldDefinitionsAsync(Guid projectId);
}
