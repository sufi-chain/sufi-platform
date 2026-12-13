using System;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Communication.Entities;

/// <summary>
/// Daily aggregated channel message statistics for dashboard reporting.
/// </summary>
public class ChannelMessageStatsDaily : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public DateTime StatDate { get; protected set; }

    public NotificationChannels Channel { get; protected set; }

    public long SentCount { get; protected set; }

    public long DeliveredCount { get; protected set; }

    public long FailedCount { get; protected set; }

    public long SkippedCount { get; protected set; }

    public DateTime LastUpdatedAt { get; protected set; }

    protected ChannelMessageStatsDaily()
    {
    }

    public ChannelMessageStatsDaily(
        Guid id,
        Guid? tenantId,
        DateTime statDate,
        NotificationChannels channel)
        : base(id)
    {
        TenantId = tenantId;
        StatDate = statDate.Date;
        Channel = channel;
        LastUpdatedAt = DateTime.UtcNow;
    }

    public virtual void Increment(ChannelMessageStatsDelta delta)
    {
        Check.NotNull(delta, nameof(delta));
        SentCount += delta.SentCount;
        DeliveredCount += delta.DeliveredCount;
        FailedCount += delta.FailedCount;
        SkippedCount += delta.SkippedCount;
        LastUpdatedAt = DateTime.UtcNow;
    }
}
