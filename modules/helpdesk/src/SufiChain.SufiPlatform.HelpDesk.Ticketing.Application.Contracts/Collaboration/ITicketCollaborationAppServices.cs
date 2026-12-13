using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

public interface ITicketSavedFilterAppService : IApplicationService
{
    Task<List<TicketSavedFilterDto>> GetListAsync();

    Task<TicketSavedFilterDto> CreateAsync(SaveTicketSavedFilterInput input);

    Task<TicketSavedFilterDto> UpdateAsync(Guid id, SaveTicketSavedFilterInput input);

    Task DeleteAsync(Guid id);
}

public interface ITicketWatcherAppService : IApplicationService
{
    Task<List<TicketWatcherDto>> GetListAsync(Guid ticketId);

    Task<List<TicketWatcherDto>> WatchAsync(Guid ticketId);

    Task<List<TicketWatcherDto>> UnwatchAsync(Guid ticketId);

    Task<List<TicketWatcherDto>> AddAsync(Guid ticketId, Guid userId);

    Task<List<TicketWatcherDto>> RemoveAsync(Guid ticketId, Guid userId);
}

public class TicketLabelNamesInput
{
    public List<string> Names { get; set; } = [];
}

public class TicketLabelItemDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public interface ITicketLabelAppService : IApplicationService
{
    Task<List<TicketLabelItemDto>> GetAsync(Guid ticketId);

    Task SetNamesAsync(Guid ticketId, TicketLabelNamesInput input);
}

public interface ITicketBulkEditAppService : IApplicationService
{
    Task<BulkEditTicketsResultDto> ApplyAsync(BulkEditTicketsInput input);
}
