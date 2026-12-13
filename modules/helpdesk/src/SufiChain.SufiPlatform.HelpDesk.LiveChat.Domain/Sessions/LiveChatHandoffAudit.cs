using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

using Volo.Abp.ObjectExtending;
namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

/// <summary>
/// Append-only handoff audit entry for a <see cref="LiveChatSessionProfile"/>.
/// Every transition writes exactly one row so the timeline is reproducible and
/// safe for future workflow engines (Elsa) to inspect.
/// </summary>
public class LiveChatHandoffAudit : AggregateRoot<Guid>, IMultiTenant, IHasExtraProperties
{
    public new ExtraPropertyDictionary ExtraProperties { get; protected set; } = new();

    public Guid? TenantId { get; protected set; }
    public Guid SessionProfileId { get; protected set; }
    public HandoffMode FromMode { get; protected set; }
    public HandoffMode ToMode { get; protected set; }
    public LiveChatHandoffReason Reason { get; protected set; }
    public Guid? ActorUserId { get; protected set; }
    public DateTime OccurredAt { get; protected set; }
    protected LiveChatHandoffAudit()
    {
    }

    public LiveChatHandoffAudit(
        Guid id,
        Guid sessionProfileId,
        HandoffMode fromMode,
        HandoffMode toMode,
        LiveChatHandoffReason reason,
        Guid? actorUserId,
        DateTime occurredAt,
        Guid? tenantId,
        ExtraPropertyDictionary? extraProperties = null)
        : base(id)
    {
        SessionProfileId = sessionProfileId;
        FromMode = fromMode;
        ToMode = toMode;
        Reason = reason;
        ActorUserId = actorUserId;
        OccurredAt = occurredAt;
        TenantId = tenantId;

        if (extraProperties != null)
        {
            foreach (var extraProperty in extraProperties)
            {
                ExtraProperties[extraProperty.Key] = extraProperty.Value;
            }
        }
    }
}
