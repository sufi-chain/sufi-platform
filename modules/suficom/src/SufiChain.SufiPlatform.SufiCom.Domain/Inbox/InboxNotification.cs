using System;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

using Volo.Abp.ObjectExtending;
namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// In-app inbox notification entity. One row per recipient (fan-out on receive).
/// </summary>
public class InboxNotification : CreationAuditedAggregateRoot<Guid>, IMultiTenant, IHasExtraProperties
{
    public new ExtraPropertyDictionary ExtraProperties { get; protected set; } = new();

    /// <summary>
    /// Tenant ID
    /// </summary>
    public Guid? TenantId { get; set; }

    /// <summary>
    /// Correlation id of the published notification (shared across fan-out rows)
    /// </summary>
    public Guid NotificationId { get; protected set; }

    /// <summary>
    /// Recipient user id
    /// </summary>
    public Guid UserId { get; protected set; }

    /// <summary>
    /// Notification title
    /// </summary>
    public string Title { get; protected set; } = string.Empty;

    /// <summary>
    /// Notification body
    /// </summary>
    public string? Body { get; protected set; }

    /// <summary>
    /// Severity level
    /// </summary>
    public InboxNotificationSeverity Severity { get; protected set; }

    /// <summary>
    /// Category name (also linked as a tags-management tag)
    /// </summary>
    public string? Category { get; protected set; }

    /// <summary>
    /// Logical source (publishing module name)
    /// </summary>
    public string? Source { get; protected set; }

    /// <summary>
    /// Optional navigation URL
    /// </summary>
    public string? Url { get; protected set; }

    /// <summary>
    /// Whether the notification has been read by the recipient
    /// </summary>
    public bool IsRead { get; protected set; }

    /// <summary>
    /// Time when the notification was read
    /// </summary>
    public DateTime? ReadTime { get; protected set; }

    protected InboxNotification()
    {
    }

    public InboxNotification(
        Guid id,
        Guid notificationId,
        Guid userId,
        string title,
        string? body,
        InboxNotificationSeverity severity,
        string? category = null,
        string? source = null,
        string? url = null,
        ExtraPropertyDictionary? extraProperties = null,
        Guid? tenantId = null)
        : base(id)
    {
        NotificationId = notificationId;
        UserId = userId;
        Title = Volo.Abp.Check.NotNullOrWhiteSpace(title, nameof(title), InboxNotificationConsts.MaxTitleLength);
        Body = body;
        Severity = severity;
        Category = category;
        Source = source;
        Url = url;
        TenantId = tenantId;
        IsRead = false;

        if (extraProperties != null)
        {
            foreach (var extraProperty in extraProperties)
            {
                ExtraProperties[extraProperty.Key] = extraProperty.Value;
            }
        }
    }

    public virtual void MarkAsRead()
    {
        if (IsRead)
        {
            return;
        }

        IsRead = true;
        ReadTime = DateTime.UtcNow;
    }

    public virtual void MarkAsUnread()
    {
        IsRead = false;
        ReadTime = null;
    }
}
