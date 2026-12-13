using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiCRM.Components;

/// <summary>
/// Loads the tenant company page for an optional deal picker.
/// Listing needs SufiCRM.Companies. Saving a deal without a company does not.
/// </summary>
internal static class CrmCompanyPicker
{
    public static async Task<List<CompanyDto>> LoadAsync(
        ICompanyAppService companies,
        Func<string, Task<bool>> isGranted,
        CompanyDto? selected = null)
    {
        var options = new List<CompanyDto>();
        if (await isGranted(CrmDealPermissions.Companies.Default))
        {
            try
            {
                var result = await companies.GetListAsync(new GetCompaniesInput
                {
                    MaxResultCount = LimitedResultRequestDto.MaxMaxResultCount,
                    SkipCount = 0
                });
                options.AddRange(result.Items);
            }
            catch (AbpAuthorizationException)
            {
            }
        }

        if (selected is not null && options.All(item => item.Id != selected.Id))
        {
            options.Insert(0, selected);
        }

        return options;
    }
}
