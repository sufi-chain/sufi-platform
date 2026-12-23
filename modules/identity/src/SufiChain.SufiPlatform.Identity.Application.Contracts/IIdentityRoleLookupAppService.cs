using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.Identity;

/// <summary>
/// Public role lookup for selectors. Search returns public roles only.
/// </summary>
[RemoteService(Name = IdentityRemoteServiceConsts.RemoteServiceName)]
public interface IIdentityRoleLookupAppService : IApplicationService
{
    Task<IdentityRoleDto> GetAsync(Guid id);

    Task<ListResultDto<IdentityRoleDto>> SearchAsync(GetIdentityRolesInput input);
}
