using SufiChain.SufiPlatform.SufiCRM.Deals;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCRM.Companies;

public class Company : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public string? Website { get; protected set; }
    public string? Email { get; protected set; }
    public string? PhoneNumber { get; protected set; }

    protected Company() { }

    public Company(Guid id, Guid? tenantId, string name, string? website = null, string? email = null, string? phoneNumber = null)
        : base(id)
    {
        TenantId = tenantId;
        SetName(name);
        SetContactInfo(website, email, phoneNumber);
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), maxLength: CrmDealConsts.MaxCompanyNameLength);
    }

    public virtual void SetContactInfo(string? website, string? email, string? phoneNumber)
    {
        Website = Limit(website, nameof(website), CrmDealConsts.MaxWebsiteLength);
        Email = Limit(email, nameof(email), CrmDealConsts.MaxEmailLength);
        PhoneNumber = Limit(phoneNumber, nameof(phoneNumber), CrmDealConsts.MaxPhoneNumberLength);
    }

    private static string? Limit(string? value, string name, int maxLength)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : Check.Length(value.Trim(), name, maxLength);
    }
}
