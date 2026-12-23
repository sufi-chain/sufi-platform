using SufiChain.SufiPlatform.Identity;

namespace SufiChain.SufiPlatform.Identity.Blazor.Public.Components;

public abstract class SufiRoleLookupInlineComponentBase : IdentityPublicComponentBase
{
    protected const int DefaultMaxResultCount = 20;

    protected IIdentityRoleLookupAppService RoleLookupAppService => LazyGetRequiredService(ref _roleLookupAppService);
    private IIdentityRoleLookupAppService? _roleLookupAppService;

    protected static string FormatRoleLabel(IdentityRoleDto role) => role.Name;

    protected virtual async Task<List<IdentityRoleDto>> SearchRolesAsync(string? filter, int maxResultCount = DefaultMaxResultCount)
    {
        var result = await RoleLookupAppService.SearchAsync(new GetIdentityRolesInput
        {
            Filter = filter,
            SkipCount = 0,
            MaxResultCount = maxResultCount
        });

        return result.Items.ToList();
    }

    protected virtual async Task<IdentityRoleDto?> TryGetRoleAsync(Guid roleId)
    {
        try
        {
            return await RoleLookupAppService.GetAsync(roleId);
        }
        catch
        {
            return null;
        }
    }
}
