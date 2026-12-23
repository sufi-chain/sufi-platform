using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.OrganizationUnits.Dtos;

namespace SufiChain.SufiPlatform.Identity.OrganizationUnits;

[AllowAnonymous]
public class OrganizationUnitLookupAppService : SufiApplicationService, IOrganizationUnitLookupAppService
{
    private readonly IOrganizationUnitRepository _organizationUnitRepository;

    public OrganizationUnitLookupAppService(IOrganizationUnitRepository organizationUnitRepository)
    {
        _organizationUnitRepository = organizationUnitRepository;
    }

    public virtual async Task<OrganizationUnitDto> GetAsync(Guid id)
    {
        return MapToDto(await _organizationUnitRepository.GetAsync(id));
    }

    public virtual async Task<List<OrganizationUnitDto>> SearchAsync(string? filter = null, int maxResultCount = 20)
    {
        var units = await _organizationUnitRepository.GetListAsync(
            sorting: nameof(OrganizationUnit.Code),
            maxResultCount: int.MaxValue,
            skipCount: 0);

        IEnumerable<OrganizationUnit> query = units;
        if (!string.IsNullOrWhiteSpace(filter))
        {
            query = query.Where(unit =>
                unit.DisplayName.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || unit.Code.Contains(filter, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .Take(maxResultCount <= 0 ? 20 : maxResultCount)
            .Select(MapToDto)
            .ToList();
    }

    private static OrganizationUnitDto MapToDto(OrganizationUnit organizationUnit)
    {
        return new OrganizationUnitDto
        {
            Id = organizationUnit.Id,
            ParentId = organizationUnit.ParentId,
            Code = organizationUnit.Code,
            DisplayName = organizationUnit.DisplayName,
            MemberCount = 0,
            RoleCount = 0,
            Children = new List<OrganizationUnitDto>()
        };
    }
}
