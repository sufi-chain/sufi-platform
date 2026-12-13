using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    public interface IHooshvareDefinitionAppService : IApplicationService
    {
        Task<HooshvareDefinitionDto> GetAsync(Guid id);

        Task<PagedResultDto<HooshvareDefinitionListDto>> GetListAsync(GetHooshvareDefinitionsInput input);

        Task<HooshvareDefinitionDto> CreateAsync(CreateHooshvareDefinitionDto input);

        Task<HooshvareDefinitionDto> UpdateAsync(Guid id, UpdateHooshvareDefinitionDto input);

        Task<ReassignHooshvareWorkspaceResultDto> ReassignWorkspaceAsync(ReassignHooshvareWorkspaceInput input);

        Task DeleteAsync(Guid id);

        Task<List<Guid>> GetMyPinnedIdsAsync();

        Task SetPinnedAsync(Guid id, SetHooshvarePinnedInput input);

        Task<HooshvarePlatformSeedDto> GetPlatformSeedAsync(Guid id);

        Task RestorePlatformSeedLocalizationAsync(Guid id);

        Task<List<HooshvarePlaygroundMcpToolDto>> GetAvailableMcpToolsAsync();

        Task<List<HooshvarePlaygroundRagProjectDto>> GetAvailableRagProjectsAsync();
    }
}
