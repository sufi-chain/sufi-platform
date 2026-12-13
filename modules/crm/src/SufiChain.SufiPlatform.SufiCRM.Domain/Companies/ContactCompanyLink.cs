using SufiChain.SufiPlatform.SufiCRM.Deals;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCRM.Companies;

public class ContactCompanyLink : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid ContactId { get; protected set; }
    public Guid CompanyId { get; protected set; }
    public string? JobTitle { get; protected set; }

    protected ContactCompanyLink() { }

    public ContactCompanyLink(Guid id, Guid? tenantId, Guid contactId, Guid companyId, string? jobTitle = null)
        : base(id)
    {
        TenantId = tenantId;
        ContactId = contactId;
        CompanyId = companyId;
        SetJobTitle(jobTitle);
    }

    public virtual void SetJobTitle(string? jobTitle)
    {
        JobTitle = string.IsNullOrWhiteSpace(jobTitle)
            ? null
            : Check.Length(jobTitle.Trim(), nameof(jobTitle), CrmDealConsts.MaxJobTitleLength);
    }
}
