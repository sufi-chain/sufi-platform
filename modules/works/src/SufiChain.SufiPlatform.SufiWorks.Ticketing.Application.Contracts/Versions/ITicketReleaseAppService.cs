using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

public interface ITicketReleaseAppService : IApplicationService
{
    Task<List<TicketVersionDto>> GetVersionsAsync(Guid projectId);

    Task<TicketVersionDto> CreateVersionAsync(SaveTicketVersionInput input);

    Task<TicketVersionDto> UpdateVersionAsync(Guid id, SaveTicketVersionInput input);

    Task DeleteVersionAsync(Guid id);

    Task<TicketVersionDto> ReleaseVersionAsync(Guid id);

    Task<TicketVersionDto> ArchiveVersionAsync(Guid id);

    Task<List<TicketComponentDto>> GetComponentsAsync(Guid projectId);

    Task<TicketComponentDto> CreateComponentAsync(SaveTicketComponentInput input);

    Task<TicketComponentDto> UpdateComponentAsync(Guid id, SaveTicketComponentInput input);

    Task DeleteComponentAsync(Guid id);

    Task<TicketPlanningLinksDto> GetTicketLinksAsync(Guid ticketId);

    Task<TicketPlanningLinksDto> SetTicketLinksAsync(Guid ticketId, SetTicketPlanningLinksInput input);

    Task<TicketRoadmapDto> GetRoadmapAsync(Guid projectId);
}
