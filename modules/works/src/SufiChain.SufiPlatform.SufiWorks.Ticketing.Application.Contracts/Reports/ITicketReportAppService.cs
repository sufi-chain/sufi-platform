using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Reports;

public interface ITicketReportAppService : IApplicationService
{
    Task<TicketReportSummaryDto> GetSummaryAsync(Guid? projectId = null);

    Task<CumulativeFlowReportDto> GetCumulativeFlowAsync(GetFlowReportInput input);

    Task<CycleTimeReportDto> GetCycleTimeAsync(GetFlowReportInput input);
}
