using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public interface IHooshvarePlaygroundAppService : IApplicationService
{
    Task<HooshvarePlaygroundDefinitionDto> GetDefinitionAsync(Guid hooshvareId);

    Task<List<HooshvarePlaygroundCatalogItemDto>> GetContextCatalogAsync(GetHooshvarePlaygroundCatalogInput input);

    Task<HooshvarePlaygroundContextValuesDto> GetContextValuesAsync(GetHooshvarePlaygroundContextValuesInput input);

    Task<List<HooshvarePlaygroundSessionDto>> GetListAsync(GetHooshvarePlaygroundSessionsInput input);

    Task<HooshvarePlaygroundSessionDto> CreateSessionAsync(CreateHooshvarePlaygroundSessionInput input);

    Task<HooshvarePlaygroundSessionDetailDto> GetSessionAsync(Guid sessionId);

    Task<HooshvarePlaygroundDraftDto> UpdateDraftAsync(Guid sessionId, UpdateHooshvarePlaygroundDraftInput input);

    Task<HooshvarePlaygroundPreviewResultDto> SendPreviewAsync(Guid sessionId, HooshvarePlaygroundPreviewInput input);

    Task<HooshvareImprovementProposalDto> GenerateProposalAsync(
        Guid sessionId,
        GenerateHooshvareImprovementProposalInput input);

    Task<HooshvareImprovementProposalDto> ReviewProposalAsync(
        Guid proposalId,
        ReviewHooshvareImprovementProposalInput input);

    Task<HooshvareEffectiveConfigurationDto> ApplyProposalAsync(
        Guid proposalId,
        ApplyHooshvareImprovementProposalInput input);

    Task RemoveOverrideAsync(Guid hooshvareId);
}
