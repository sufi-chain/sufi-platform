using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;

[Route("api/ai/hooshvare/playground")]
public class HooshvarePlaygroundController : SufiControllerBase, IHooshvarePlaygroundAppService
{
    protected IHooshvarePlaygroundAppService AppService { get; }

    public HooshvarePlaygroundController(IHooshvarePlaygroundAppService appService)
    {
        AppService = appService;
    }

    [HttpGet("definitions/{hooshvareId:guid}")]
    public virtual Task<HooshvarePlaygroundDefinitionDto> GetDefinitionAsync(Guid hooshvareId)
        => AppService.GetDefinitionAsync(hooshvareId);

    [HttpGet("catalog")]
    public virtual Task<List<HooshvarePlaygroundCatalogItemDto>> GetContextCatalogAsync(
        GetHooshvarePlaygroundCatalogInput input)
        => AppService.GetContextCatalogAsync(input);

    [HttpGet("context-values")]
    public virtual Task<HooshvarePlaygroundContextValuesDto> GetContextValuesAsync(
        GetHooshvarePlaygroundContextValuesInput input)
        => AppService.GetContextValuesAsync(input);

    [HttpGet("sessions")]
    public virtual Task<List<HooshvarePlaygroundSessionDto>> GetListAsync(
        GetHooshvarePlaygroundSessionsInput input)
        => AppService.GetListAsync(input);

    [HttpPost("sessions")]
    public virtual Task<HooshvarePlaygroundSessionDto> CreateSessionAsync(
        CreateHooshvarePlaygroundSessionInput input)
        => AppService.CreateSessionAsync(input);

    [HttpGet("sessions/{sessionId:guid}")]
    public virtual Task<HooshvarePlaygroundSessionDetailDto> GetSessionAsync(Guid sessionId)
        => AppService.GetSessionAsync(sessionId);

    [HttpPut("sessions/{sessionId:guid}/draft")]
    public virtual Task<HooshvarePlaygroundDraftDto> UpdateDraftAsync(
        Guid sessionId,
        UpdateHooshvarePlaygroundDraftInput input)
        => AppService.UpdateDraftAsync(sessionId, input);

    [HttpPost("sessions/{sessionId:guid}/preview")]
    public virtual Task<HooshvarePlaygroundPreviewResultDto> SendPreviewAsync(
        Guid sessionId,
        HooshvarePlaygroundPreviewInput input)
        => AppService.SendPreviewAsync(sessionId, input);

    [HttpPost("sessions/{sessionId:guid}/proposals")]
    public virtual Task<HooshvareImprovementProposalDto> GenerateProposalAsync(
        Guid sessionId,
        GenerateHooshvareImprovementProposalInput input)
        => AppService.GenerateProposalAsync(sessionId, input);

    [HttpPut("proposals/{proposalId:guid}/review")]
    public virtual Task<HooshvareImprovementProposalDto> ReviewProposalAsync(
        Guid proposalId,
        ReviewHooshvareImprovementProposalInput input)
        => AppService.ReviewProposalAsync(proposalId, input);

    [HttpPost("proposals/{proposalId:guid}/apply")]
    public virtual Task<HooshvareEffectiveConfigurationDto> ApplyProposalAsync(
        Guid proposalId,
        ApplyHooshvareImprovementProposalInput input)
        => AppService.ApplyProposalAsync(proposalId, input);

    [HttpDelete("definitions/{hooshvareId:guid}/override")]
    public virtual Task RemoveOverrideAsync(Guid hooshvareId)
        => AppService.RemoveOverrideAsync(hooshvareId);
}
