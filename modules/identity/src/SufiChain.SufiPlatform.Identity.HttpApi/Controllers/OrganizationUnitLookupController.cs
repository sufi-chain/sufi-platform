using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.Identity.OrganizationUnits;
using SufiChain.SufiPlatform.Identity.OrganizationUnits.Dtos;
using Volo.Abp;

namespace SufiChain.SufiPlatform.Identity.Controllers;

[Area(IdentityRemoteServiceConsts.ModuleName)]
[RemoteService(Name = IdentityRemoteServiceConsts.RemoteServiceName)]
[AllowAnonymous]
[Route("api/identity/organization-units/lookup")]
public class OrganizationUnitLookupController : SufiControllerBase, IOrganizationUnitLookupAppService
{
    private readonly IOrganizationUnitLookupAppService _lookupAppService;

    public OrganizationUnitLookupController(IOrganizationUnitLookupAppService lookupAppService)
    {
        _lookupAppService = lookupAppService;
    }

    [HttpGet]
    [Route("{id}")]
    public virtual Task<OrganizationUnitDto> GetAsync(Guid id)
    {
        return _lookupAppService.GetAsync(id);
    }

    [HttpGet]
    public virtual Task<List<OrganizationUnitDto>> SearchAsync(string? filter = null, int maxResultCount = 20)
    {
        return _lookupAppService.SearchAsync(filter, maxResultCount);
    }
}
