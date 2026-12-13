using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;

[Authorize(AIHooshvarePermissions.Use)]
[Route("api/ai/hooshvare/catalog")]
public class HooshvareCatalogController : SufiControllerBase, IHooshvareCatalogAppService
{
    protected IHooshvareCatalogAppService AppService { get; }

    public HooshvareCatalogController(IHooshvareCatalogAppService appService)
    {
        AppService = appService;
    }

    [HttpGet("{id:guid}")]
    public virtual Task<HooshvareCatalogItemDto> GetAsync(Guid id)
    {
        return AppService.GetAsync(id);
    }

    [HttpGet("by-key/{key}")]
    public virtual Task<HooshvareCatalogItemDto> GetByKeyAsync(string key)
    {
        return AppService.GetByKeyAsync(key);
    }

    [HttpGet]
    public virtual Task<List<HooshvareCatalogItemDto>> GetListAsync(GetHooshvareCatalogInput input)
    {
        return AppService.GetListAsync(input);
    }

    [HttpGet("{id:guid}/existing")]
    public virtual Task<HooshvareCatalogItemDto> FindExistingAsync(Guid id)
    {
        return AppService.FindExistingAsync(id);
    }
}
