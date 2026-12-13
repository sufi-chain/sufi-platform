using SufiChain.SufiPlatform.SufiCRM;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCRM.Activities;

public class Activity : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Subject { get; protected set; } = string.Empty;
    public string? Body { get; protected set; }
    public ActivityType Type { get; protected set; }
    public DateTime OccurredAt { get; protected set; }
    public Guid? DealId { get; protected set; }
    public Guid? ContactId { get; protected set; }
    public Guid? CompanyId { get; protected set; }

    protected Activity() { }

    public Activity(
        Guid id,
        Guid? tenantId,
        string subject,
        ActivityType type,
        DateTime occurredAt,
        Guid? dealId,
        Guid? contactId,
        Guid? companyId,
        string? body = null)
        : base(id)
    {
        TenantId = tenantId;
        SetSubject(subject);
        SetBody(body);
        Type = type;
        OccurredAt = occurredAt;
        SetTargets(dealId, contactId, companyId);
    }

    public virtual void SetSubject(string subject)
    {
        Subject = Check.NotNullOrWhiteSpace(subject, nameof(subject), maxLength: CrmDealConsts.MaxActivitySubjectLength);
    }

    public virtual void SetBody(string? body)
    {
        Body = string.IsNullOrWhiteSpace(body)
            ? null
            : Check.Length(body, nameof(body), CrmDealConsts.MaxActivityBodyLength);
    }

    public virtual void SetType(ActivityType type)
    {
        Type = type;
    }

    public virtual void SetOccurredAt(DateTime occurredAt)
    {
        OccurredAt = occurredAt;
    }

    public virtual void SetTargets(Guid? dealId, Guid? contactId, Guid? companyId)
    {
        if (dealId is null && contactId is null && companyId is null)
        {
            throw new BusinessException(CrmErrorCodes.ActivityTargetRequired);
        }

        DealId = dealId;
        ContactId = contactId;
        CompanyId = companyId;
    }
}
