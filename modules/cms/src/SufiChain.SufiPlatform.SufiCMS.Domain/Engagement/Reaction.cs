using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement;

public class Reaction : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid PageId { get; protected set; }
    public string Kind { get; protected set; } = string.Empty;
    public long Count { get; protected set; }

    protected Reaction() { }

    public Reaction(Guid id, Guid pageId, string kind, Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        PageId = pageId;
        Kind = Check.NotNullOrWhiteSpace(kind, nameof(kind), CMSConsts.MaxKeyLength);
        Count = 0;
    }

    public virtual void Increment()
    {
        Count++;
    }
}
