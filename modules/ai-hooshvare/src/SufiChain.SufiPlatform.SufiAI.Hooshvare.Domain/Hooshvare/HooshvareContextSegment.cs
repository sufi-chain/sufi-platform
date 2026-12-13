using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareContextSegment : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }
    public virtual Guid SessionId { get; protected set; }
    public virtual Guid? TurnId { get; protected set; }
    public virtual string SegmentKey { get; protected set; } = string.Empty;
    public virtual string DisplayName { get; protected set; } = string.Empty;
    public virtual int EstimatedTokens { get; protected set; }
    public virtual int SortOrder { get; protected set; }

    protected HooshvareContextSegment()
    {
    }

    public HooshvareContextSegment(
        Guid id,
        Guid? tenantId,
        Guid sessionId,
        Guid? turnId,
        string segmentKey,
        string displayName,
        int estimatedTokens,
        int sortOrder)
        : base(id)
    {
        TenantId = tenantId;
        SessionId = sessionId;
        TurnId = turnId;
        SegmentKey = segmentKey;
        DisplayName = displayName;
        EstimatedTokens = estimatedTokens;
        SortOrder = sortOrder;
    }
}
