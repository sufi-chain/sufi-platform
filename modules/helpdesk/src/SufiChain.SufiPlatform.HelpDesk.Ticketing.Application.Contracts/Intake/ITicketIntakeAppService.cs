using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

public interface ITicketIntakeAppService : IApplicationService
{
    Task<TicketIntakeProjectsDto> GetProjectsAsync();

    Task<TicketIntakeSettingsDto> GetSettingsAsync(Guid projectId);

    Task<TicketIntakeSettingsDto> SaveSettingsAsync(Guid projectId, TicketIntakeSettingsDto input);

    Task<TicketIntakeProgressDto> StartAsync(StartTicketIntakeInput input);

    Task<TicketIntakeProgressDto> AnswerAsync(AnswerTicketIntakeInput input);
}
