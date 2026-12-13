using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement;

public class Rating : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid PageId { get; protected set; }
    public Guid? UserId { get; protected set; }
    public string? SessionKey { get; protected set; }
    public int Value { get; protected set; }

    protected Rating() { }

    public Rating(Guid id, Guid pageId, int value, Guid? tenantId = null, Guid? userId = null, string? sessionKey = null) : base(id)
    {
        TenantId = tenantId;
        PageId = pageId;
        UserId = userId;
        SessionKey = sessionKey?.Trim();
        SetValue(value);
    }

    public virtual void SetValue(int value)
    {
        if (value is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Rating value must be between 1 and 5.");
        }

        Value = value;
    }
}
