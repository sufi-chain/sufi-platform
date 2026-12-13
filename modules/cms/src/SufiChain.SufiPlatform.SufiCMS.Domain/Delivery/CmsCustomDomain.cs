using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public class CmsCustomDomain : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Host { get; protected set; } = string.Empty;
    public CmsCustomDomainStatus Status { get; protected set; }
    public string VerificationToken { get; protected set; } = string.Empty;
    public DateTime? VerifiedAt { get; protected set; }

    protected CmsCustomDomain()
    {
    }

    public CmsCustomDomain(Guid id, Guid tenantId, string host, string verificationToken)
        : base(id)
    {
        TenantId = tenantId;
        Host = Check.NotNullOrWhiteSpace(host, nameof(host), CMSConsts.MaxHostLength);
        VerificationToken = Check.NotNullOrWhiteSpace(verificationToken, nameof(verificationToken), CMSConsts.MaxHashLength);
        Status = CmsCustomDomainStatus.Pending;
    }

    public virtual void MarkVerified(DateTime verifiedAt)
    {
        Status = CmsCustomDomainStatus.Verified;
        VerifiedAt = verifiedAt;
    }
}
