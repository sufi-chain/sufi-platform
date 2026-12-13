using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCRM.Features;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiCRM.Companies;

[Authorize(CrmDealPermissions.Companies.Default)]
[RequiresFeature(SufiCrmDealFeatures.Enable)]
public class CompanyAppService : SufiApplicationService, ICompanyAppService
{
    private readonly IRepository<Company, Guid> _companies;
    private readonly IRepository<ContactCompanyLink, Guid> _links;

    public CompanyAppService(
        IRepository<Company, Guid> companies,
        IRepository<ContactCompanyLink, Guid> links)
    {
        _companies = companies;
        _links = links;
        LocalizationResource = typeof(CrmResource);
    }

    public virtual async Task<CompanyDto> GetAsync(Guid id)
    {
        return Map(await _companies.GetAsync(id));
    }

    public virtual async Task<PagedResultDto<CompanyDto>> GetListAsync(GetCompaniesInput input)
    {
        var query = await _companies.GetQueryableAsync();
        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            var keyword = input.Keyword.Trim();
            query = query.Where(x =>
                x.Name.Contains(keyword) ||
                (x.Email != null && x.Email.Contains(keyword)) ||
                (x.PhoneNumber != null && x.PhoneNumber.Contains(keyword)));
        }

        var total = await AsyncExecuter.CountAsync(query);
        query = query.OrderBy(x => x.Name).Skip(input.SkipCount).Take(input.MaxResultCount);
        var items = await AsyncExecuter.ToListAsync(query);
        return new PagedResultDto<CompanyDto>(total, items.Select(Map).ToList());
    }

    [Authorize(CrmDealPermissions.Companies.Create)]
    public virtual async Task<CompanyDto> CreateAsync(CreateUpdateCompanyDto input)
    {
        var company = new Company(GuidGenerator.Create(), CurrentTenant.Id, input.Name, input.Website, input.Email, input.PhoneNumber);
        await _companies.InsertAsync(company, autoSave: true);
        return Map(company);
    }

    [Authorize(CrmDealPermissions.Companies.Edit)]
    public virtual async Task<CompanyDto> UpdateAsync(Guid id, CreateUpdateCompanyDto input)
    {
        var company = await _companies.GetAsync(id);
        company.SetName(input.Name);
        company.SetContactInfo(input.Website, input.Email, input.PhoneNumber);
        await _companies.UpdateAsync(company, autoSave: true);
        return Map(company);
    }

    [Authorize(CrmDealPermissions.Companies.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var links = await _links.GetQueryableAsync();
        var related = await AsyncExecuter.ToListAsync(links.Where(x => x.CompanyId == id));
        if (related.Count > 0)
        {
            await _links.DeleteManyAsync(related, autoSave: true);
        }

        await _companies.DeleteAsync(id);
    }

    private static CompanyDto Map(Company company)
    {
        return new CompanyDto
        {
            Id = company.Id,
            Name = company.Name,
            Website = company.Website,
            Email = company.Email,
            PhoneNumber = company.PhoneNumber,
            CreationTime = company.CreationTime,
            CreatorId = company.CreatorId,
            LastModificationTime = company.LastModificationTime,
            LastModifierId = company.LastModifierId
        };
    }
}
