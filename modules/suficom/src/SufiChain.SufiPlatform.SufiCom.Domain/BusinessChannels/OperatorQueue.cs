using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// A named queue in the Chat operator inbox. A channel stores one of these as its default queue.
/// An inbound message on a bound account copies that queue onto the Chat session.
/// </summary>
public class OperatorQueue : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string Name { get; protected set; } = string.Empty;

    protected OperatorQueue()
    {
    }

    public OperatorQueue(Guid id, Guid? tenantId, string name)
        : base(id)
    {
        TenantId = tenantId;
        SetName(name);
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), ChannelConsts.MaxNameLength).Trim();
    }
}
