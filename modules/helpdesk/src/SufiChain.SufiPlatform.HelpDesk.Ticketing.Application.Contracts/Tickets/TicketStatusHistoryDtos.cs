using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class GetTicketStatusHistoryInput : PagedResultRequestDto
{
    public Guid TicketId { get; set; }
}

public class TicketStatusHistoryItemDto
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }

    public Guid? FromStatusId { get; set; }

    public string FromStatusName { get; set; } = string.Empty;

    public Guid ToStatusId { get; set; }

    public string ToStatusName { get; set; } = string.Empty;

    public DateTime At { get; set; }

    public Guid? ByUserId { get; set; }

    public string ByUserName { get; set; } = string.Empty;
}

public interface ITicketStatusHistoryAppService : IApplicationService
{
    Task<PagedResultDto<TicketStatusHistoryItemDto>> GetListAsync(
        GetTicketStatusHistoryInput input,
        CancellationToken cancellationToken = default);
}
