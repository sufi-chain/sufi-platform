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
public class ContactCompanyLinkAppService : SufiApplicationService, IContactCompanyLinkAppService
{
    private readonly IRepository<ContactCompanyLink, Guid> _links;
    private readonly IRepository<Company, Guid> _companies;

    public ContactCompanyLinkAppService(
        IRepository<ContactCompanyLink, Guid> links,
        IRepository<Company, Guid> companies)
    {
        _links = links;
        _companies = companies;
        LocalizationResource = typeof(CrmResource);
    }

    public virtual async Task<ListResultDto<ContactCompanyLinkDto>> GetListByCompanyAsync(Guid companyId)
    {
        await _companies.GetAsync(companyId);
        var query = await _links.GetQueryableAsync();
        var items = await AsyncExecuter.ToListAsync(query.Where(x => x.CompanyId == companyId));
        return new ListResultDto<ContactCompanyLinkDto>(items.Select(Map).ToList());
    }

    public virtual async Task<ListResultDto<ContactCompanyLinkDto>> GetListByContactAsync(Guid contactId)
    {
        var query = await _links.GetQueryableAsync();
        var items = await AsyncExecuter.ToListAsync(query.Where(x => x.ContactId == contactId));
        return new ListResultDto<ContactCompanyLinkDto>(items.Select(Map).ToList());
    }

    [Authorize(CrmDealPermissions.Companies.Edit)]
    public virtual async Task<ContactCompanyLinkDto> LinkAsync(LinkContactToCompanyInput input)
    {
        await _companies.GetAsync(input.CompanyId);
        var query = await _links.GetQueryableAsync();
        var existing = await AsyncExecuter.FirstOrDefaultAsync(
            query.Where(x => x.CompanyId == input.CompanyId && x.ContactId == input.ContactId));
        if (existing is not null)
        {
            existing.SetJobTitle(input.JobTitle);
            await _links.UpdateAsync(existing, autoSave: true);
            return Map(existing);
        }

        var link = new ContactCompanyLink(GuidGenerator.Create(), CurrentTenant.Id, input.ContactId, input.CompanyId, input.JobTitle);
        await _links.InsertAsync(link, autoSave: true);
        return Map(link);
    }

    [Authorize(CrmDealPermissions.Companies.Edit)]
    public virtual async Task UnlinkAsync(Guid companyId, Guid contactId)
    {
        var query = await _links.GetQueryableAsync();
        var existing = await AsyncExecuter.FirstOrDefaultAsync(
            query.Where(x => x.CompanyId == companyId && x.ContactId == contactId));
        if (existing is not null)
        {
            await _links.DeleteAsync(existing, autoSave: true);
        }
    }

    private static ContactCompanyLinkDto Map(ContactCompanyLink link)
    {
        return new ContactCompanyLinkDto
        {
            Id = link.Id,
            ContactId = link.ContactId,
            CompanyId = link.CompanyId,
            JobTitle = link.JobTitle
        };
    }
}
