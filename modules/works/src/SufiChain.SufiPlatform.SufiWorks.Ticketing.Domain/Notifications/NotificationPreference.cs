using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

/// <summary>
/// Per-event notification channel matrix row. <see cref="ProjectId"/> null = tenant-global default;
/// non-null = project-scoped override managed in Project Settings.
/// </summary>
public class NotificationPreference : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid? ProjectId { get; protected set; }

    public string EventName { get; protected set; } = string.Empty;

    public TicketingNotificationChannels Channels { get; protected set; }

    protected NotificationPreference()
    {
    }

    public NotificationPreference(
        Guid id,
        Guid? tenantId,
        string eventName,
        TicketingNotificationChannels channels,
        Guid? projectId = null)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        EventName = Check.NotNullOrWhiteSpace(eventName, nameof(eventName), TicketingConsts.MaxNotificationEventNameLength);
        Channels = channels;
    }

    public virtual void SetChannels(TicketingNotificationChannels channels)
    {
        Channels = channels;
    }
}
