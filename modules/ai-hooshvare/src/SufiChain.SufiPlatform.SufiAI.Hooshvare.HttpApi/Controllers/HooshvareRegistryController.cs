using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;

/// <summary>
/// HTTP surface for <see cref="IHooshvareRegistryIntegrationService"/>.
/// </summary>
[Authorize(AIHooshvarePermissions.Use)]
[Route("api/ai/hooshvare/registry")]
public class HooshvareRegistryController : SufiControllerBase, IHooshvareRegistryIntegrationService
{
    protected IHooshvareRegistryIntegrationService IntegrationService { get; }

    public HooshvareRegistryController(IHooshvareRegistryIntegrationService integrationService)
    {
        IntegrationService = integrationService;
    }

    [HttpGet("by-key/{key}")]
    public virtual Task<HooshvareRegistryRuntimeDto> GetByKeyAsync(string key)
    {
        return IntegrationService.GetByKeyAsync(key);
    }

    [HttpGet("id-by-key/{key}")]
    public virtual Task<Guid> GetIdByKeyAsync(string key)
    {
        return IntegrationService.GetIdByKeyAsync(key);
    }

    [HttpGet]
    public virtual Task<List<HooshvareRegistryItemDto>> GetListAsync(
        HooshvareKind? kind = null,
        string? purpose = null,
        bool includePublicOnly = false)
    {
        return IntegrationService.GetListAsync(kind, purpose, includePublicOnly);
    }
}
