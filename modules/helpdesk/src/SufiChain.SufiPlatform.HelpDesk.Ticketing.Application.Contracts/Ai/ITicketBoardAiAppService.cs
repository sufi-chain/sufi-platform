using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

public interface ITicketBoardAiAppService : IApplicationService
{
    Task<TicketBoardAiSummaryDto> SummarizeAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default);

    Task<TicketBoardAiAttentionDto> FindStuckOrOverdueAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default);

    Task<TicketBoardAiRebalanceDto> SuggestRebalanceAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default);
}
