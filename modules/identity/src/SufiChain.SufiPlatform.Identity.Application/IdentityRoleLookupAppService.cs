using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.Identity;

[AllowAnonymous]
public class IdentityRoleLookupAppService : SufiApplicationService, IIdentityRoleLookupAppService
{
    protected IIdentityRoleRepository RoleRepository { get; }

    public IdentityRoleLookupAppService(IIdentityRoleRepository roleRepository)
    {
        RoleRepository = roleRepository;
    }

    public virtual async Task<IdentityRoleDto> GetAsync(Guid id)
    {
        return MapToDto(await RoleRepository.GetAsync(id));
    }

    public virtual async Task<ListResultDto<IdentityRoleDto>> SearchAsync(GetIdentityRolesInput input)
    {
        var roles = await RoleRepository.GetListAsync(
            sorting: input.Sorting,
            maxResultCount: int.MaxValue,
            skipCount: 0,
            filter: input.Filter);

        var publicRoles = roles
            .Where(role => role.IsPublic)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(MapToDto)
            .ToList();

        return new ListResultDto<IdentityRoleDto>(publicRoles);
    }

    protected virtual IdentityRoleDto MapToDto(IdentityRole role)
    {
        return new IdentityRoleDto
        {
            Id = role.Id,
            Name = role.Name,
            IsDefault = role.IsDefault,
            IsStatic = role.IsStatic,
            IsPublic = role.IsPublic,
            ConcurrencyStamp = role.ConcurrencyStamp,
            CreationTime = role.CreationTime
        };
    }
}
