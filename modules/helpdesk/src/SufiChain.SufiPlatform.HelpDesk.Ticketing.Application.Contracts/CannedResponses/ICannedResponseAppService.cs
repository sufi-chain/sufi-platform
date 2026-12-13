using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.CannedResponses;

public interface ICannedResponseAppService : IApplicationService
{
    Task<List<CannedResponseDto>> GetListAsync();

    Task<CannedResponseDto> CreateAsync(CreateCannedResponseDto input);

    Task<CannedResponseDto> UpdateAsync(Guid id, UpdateCannedResponseDto input);

    Task DeleteAsync(Guid id);
}
