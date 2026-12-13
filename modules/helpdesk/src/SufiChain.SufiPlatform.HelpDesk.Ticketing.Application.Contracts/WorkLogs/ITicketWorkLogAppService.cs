using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;

public interface ITicketWorkLogAppService : IApplicationService
{
    Task<TicketTimeSummaryDto> GetTicketTimeAsync(Guid ticketId);

    Task<TicketWorkLogDto> CreateAsync(Guid ticketId, CreateTicketWorkLogInput input);

    Task<TicketWorkLogDto> UpdateAsync(Guid id, UpdateTicketWorkLogInput input);

    Task DeleteAsync(Guid id);

    Task<TicketTimeSummaryDto> SetRemainingEstimateAsync(Guid ticketId, SetRemainingEstimateInput input);

    Task<TicketTimesheetDto> GetTimesheetAsync(GetTicketTimesheetInput input);
}
