using SufiChain.SufiPlatform.Identity.OrganizationUnits.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.Identity.OrganizationUnits;

/// <summary>
/// Public organization-unit lookup for selectors. Returns labels only.
/// </summary>
[RemoteService(Name = IdentityRemoteServiceConsts.RemoteServiceName)]
public interface IOrganizationUnitLookupAppService : IApplicationService
{
    Task<OrganizationUnitDto> GetAsync(Guid id);

    Task<List<OrganizationUnitDto>> SearchAsync(string? filter = null, int maxResultCount = 20);
}
