using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.Identity.Controllers;

[Area(IdentityRemoteServiceConsts.ModuleName)]
[RemoteService(Name = IdentityRemoteServiceConsts.RemoteServiceName)]
[AllowAnonymous]
[Route("api/identity/roles/lookup")]
public class IdentityRoleLookupController : SufiControllerBase, IIdentityRoleLookupAppService
{
    private readonly IIdentityRoleLookupAppService _lookupAppService;

    public IdentityRoleLookupController(IIdentityRoleLookupAppService lookupAppService)
    {
        _lookupAppService = lookupAppService;
    }

    [HttpGet]
    [Route("{id}")]
    public virtual Task<IdentityRoleDto> GetAsync(Guid id)
    {
        return _lookupAppService.GetAsync(id);
    }

    [HttpGet]
    public virtual Task<ListResultDto<IdentityRoleDto>> SearchAsync(GetIdentityRolesInput input)
    {
        return _lookupAppService.SearchAsync(input);
    }
}
