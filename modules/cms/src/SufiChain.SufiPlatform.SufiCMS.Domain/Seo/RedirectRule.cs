using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public class RedirectRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string FromPath { get; protected set; } = string.Empty;
    public string ToPath { get; protected set; } = string.Empty;
    public RedirectType Type { get; protected set; } = RedirectType.Permanent;
    public bool IsActive { get; protected set; }
    public DateTime? StartsAt { get; protected set; }
    public DateTime? EndsAt { get; protected set; }

    protected RedirectRule() { }

    public RedirectRule(Guid id, string fromPath, string toPath, RedirectType type, Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        FromPath = Check.NotNullOrWhiteSpace(fromPath, nameof(fromPath), CMSConsts.MaxRouteLength);
        SetTarget(toPath, type);
        IsActive = true;
    }

    public virtual void SetWindow(DateTime? startsAt, DateTime? endsAt)
    {
        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public virtual void SetTarget(string toPath, RedirectType type)
    {
        Type = type;
        if (type == RedirectType.Gone)
        {
            ToPath = string.IsNullOrWhiteSpace(toPath)
                ? string.Empty
                : Check.Length(toPath.Trim(), nameof(toPath), CMSConsts.MaxRouteLength)!;
            return;
        }

        ToPath = Check.NotNullOrWhiteSpace(toPath, nameof(toPath), CMSConsts.MaxRouteLength);
    }

    public virtual void Activate() => IsActive = true;
    public virtual void Deactivate() => IsActive = false;
}
