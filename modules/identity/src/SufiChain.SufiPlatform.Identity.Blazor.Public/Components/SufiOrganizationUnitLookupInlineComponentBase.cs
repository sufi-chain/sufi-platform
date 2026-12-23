using SufiChain.SufiPlatform.Identity.OrganizationUnits;
using SufiChain.SufiPlatform.Identity.OrganizationUnits.Dtos;

namespace SufiChain.SufiPlatform.Identity.Blazor.Public.Components;

public abstract class SufiOrganizationUnitLookupInlineComponentBase : IdentityPublicComponentBase
{
    protected const int DefaultMaxResultCount = 20;

    protected IOrganizationUnitLookupAppService OrganizationUnitLookupAppService =>
        LazyGetRequiredService(ref _organizationUnitLookupAppService);

    private IOrganizationUnitLookupAppService? _organizationUnitLookupAppService;

    protected static string FormatOrganizationUnitLabel(OrganizationUnitDto organizationUnit)
    {
        return $"({organizationUnit.Code}) {organizationUnit.DisplayName}";
    }

    protected virtual async Task<List<OrganizationUnitDto>> SearchOrganizationUnitsAsync(
        string? filter,
        int maxResultCount = DefaultMaxResultCount)
    {
        return await OrganizationUnitLookupAppService.SearchAsync(filter, maxResultCount);
    }

    protected virtual async Task<OrganizationUnitDto?> TryGetOrganizationUnitAsync(Guid organizationUnitId)
    {
        try
        {
            return await OrganizationUnitLookupAppService.GetAsync(organizationUnitId);
        }
        catch
        {
            return null;
        }
    }

    protected void InvalidateOrganizationUnitCache()
    {
    }
}
