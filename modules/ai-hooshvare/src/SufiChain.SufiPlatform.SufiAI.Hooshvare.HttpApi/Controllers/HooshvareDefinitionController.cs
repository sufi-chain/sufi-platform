using Microsoft.AspNetCore.Mvc;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.Application.Dtos;

using SufiChain.SufiPlatform.AspNetCore.Mvc;

using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

using System.Collections.Generic;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;



[Route("api/ai/hooshvare/definitions")]

public class HooshvareDefinitionController : SufiControllerBase, IHooshvareDefinitionAppService

{

    protected IHooshvareDefinitionAppService AppService { get; }



    public HooshvareDefinitionController(IHooshvareDefinitionAppService appService)

    {

        AppService = appService;

    }



    [HttpGet("{id:guid}")]

    public virtual Task<HooshvareDefinitionDto> GetAsync(Guid id)

    {

        return AppService.GetAsync(id);

    }



    [HttpGet]

    public virtual Task<PagedResultDto<HooshvareDefinitionListDto>> GetListAsync(GetHooshvareDefinitionsInput input)

    {

        return AppService.GetListAsync(input);

    }



    [HttpPost]

    public virtual Task<HooshvareDefinitionDto> CreateAsync(CreateHooshvareDefinitionDto input)

    {

        return AppService.CreateAsync(input);

    }



    [HttpPut("{id}")]

    public virtual Task<HooshvareDefinitionDto> UpdateAsync(Guid id, UpdateHooshvareDefinitionDto input)

    {

        return AppService.UpdateAsync(id, input);

    }

    [HttpPost("reassign-workspace")]
    public virtual Task<ReassignHooshvareWorkspaceResultDto> ReassignWorkspaceAsync(
        ReassignHooshvareWorkspaceInput input)
    {
        return AppService.ReassignWorkspaceAsync(input);
    }



    [HttpDelete("{id}")]

    public virtual Task DeleteAsync(Guid id)

    {

        return AppService.DeleteAsync(id);

    }



    [HttpGet("my-pinned")]

    public virtual Task<List<Guid>> GetMyPinnedIdsAsync()

    {

        return AppService.GetMyPinnedIdsAsync();

    }



    [HttpPut("{id:guid}/pinned")]

    public virtual Task SetPinnedAsync(Guid id, SetHooshvarePinnedInput input)

    {

        return AppService.SetPinnedAsync(id, input);

    }



    [HttpGet("{id:guid}/platform-seed")]
    public virtual Task<HooshvarePlatformSeedDto> GetPlatformSeedAsync(Guid id)
    {
        return AppService.GetPlatformSeedAsync(id);
    }

    [HttpPost("{id:guid}/platform-seed/restore-localization")]
    public virtual Task RestorePlatformSeedLocalizationAsync(Guid id)
    {
        return AppService.RestorePlatformSeedLocalizationAsync(id);
    }

    [HttpGet("available-mcp-tools")]

    public virtual Task<List<HooshvarePlaygroundMcpToolDto>> GetAvailableMcpToolsAsync()

    {

        return AppService.GetAvailableMcpToolsAsync();

    }



    [HttpGet("available-rag-projects")]

    public virtual Task<List<HooshvarePlaygroundRagProjectDto>> GetAvailableRagProjectsAsync()

    {

        return AppService.GetAvailableRagProjectsAsync();

    }

}

