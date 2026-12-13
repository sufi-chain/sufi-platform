using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCRM.Companies;

public class CompanyDto : AuditedEntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string? Website { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
}

public class CreateUpdateCompanyDto
{
    public string Name { get; set; } = string.Empty;
    public string? Website { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
}

public class GetCompaniesInput : PagedAndSortedResultRequestDto
{
    public string? Keyword { get; set; }
}

public class ContactCompanyLinkDto : EntityDto<Guid>
{
    public Guid ContactId { get; set; }
    public Guid CompanyId { get; set; }
    public string? JobTitle { get; set; }
}

public class LinkContactToCompanyInput
{
    public Guid ContactId { get; set; }
    public Guid CompanyId { get; set; }
    public string? JobTitle { get; set; }
}

public interface ICompanyAppService : IApplicationService
{
    Task<CompanyDto> GetAsync(Guid id);
    Task<PagedResultDto<CompanyDto>> GetListAsync(GetCompaniesInput input);
    Task<CompanyDto> CreateAsync(CreateUpdateCompanyDto input);
    Task<CompanyDto> UpdateAsync(Guid id, CreateUpdateCompanyDto input);
    Task DeleteAsync(Guid id);
}

public interface IContactCompanyLinkAppService : IApplicationService
{
    Task<ListResultDto<ContactCompanyLinkDto>> GetListByCompanyAsync(Guid companyId);
    Task<ListResultDto<ContactCompanyLinkDto>> GetListByContactAsync(Guid contactId);
    Task<ContactCompanyLinkDto> LinkAsync(LinkContactToCompanyInput input);
    Task UnlinkAsync(Guid companyId, Guid contactId);
}
