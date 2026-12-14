using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.Data;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Domain service that materializes published notification events into
/// per-user inbox rows, categorizes them via tags-management, and pushes
/// real-time updates.
/// </summary>
public class InboxNotificationManager : DomainService
{
    protected IInboxNotificationRepository NotificationRepository { get; }
    protected IInboxRecipientResolver RecipientResolver { get; }
    protected IInboxRealTimeNotifier RealTimeNotifier { get; }
    protected IInboxCategoryTagService CategoryTagService { get; }
    protected ChannelMessageAuditManager AuditManager { get; }

    public InboxNotificationManager(
        IInboxNotificationRepository notificationRepository,
        IInboxRecipientResolver recipientResolver,
        IInboxRealTimeNotifier realTimeNotifier,
        IInboxCategoryTagService categoryTagService,
        ChannelMessageAuditManager auditManager)
    {
        NotificationRepository = notificationRepository;
        RecipientResolver = recipientResolver;
        RealTimeNotifier = realTimeNotifier;
        CategoryTagService = categoryTagService;
        AuditManager = auditManager;
    }

    /// <summary>
    /// Creates inbox rows (fan-out per recipient) from a published notification event.
    /// </summary>
    public virtual async Task CreateFromEventAsync(InboxNotificationEto eventData)
    {
        using (CurrentTenant.Change(eventData.TenantId))
        {
            var userIds = eventData.ToAllUsers
                ? await RecipientResolver.GetAllUserIdsAsync(eventData.TenantId)
                : eventData.UserIds.Distinct().ToList();

            if (userIds.Count == 0)
            {
                await AuditManager.CreateSkippedAsync(
                    eventData.NotificationId,
                    NotificationChannels.InApp,
                    "No resolvable in-app recipients.",
                    eventData.TenantId,
                    source: Truncate(eventData.Source, InboxNotificationConsts.MaxSourceLength),
                    category: Truncate(eventData.Category, InboxNotificationConsts.MaxCategoryLength),
                    failureCode: "NoRecipients");

                Logger.LogWarning(
                    "Inbox notification {NotificationId} ('{Title}') has no resolvable recipients; skipping.",
                    eventData.NotificationId,
                    eventData.Title);
                return;
            }

            var title = Truncate(eventData.Title, InboxNotificationConsts.MaxTitleLength)!;
            var body = Truncate(eventData.Body, InboxNotificationConsts.MaxBodyLength);
            var category = Truncate(eventData.Category, InboxNotificationConsts.MaxCategoryLength);
            var source = Truncate(eventData.Source, InboxNotificationConsts.MaxSourceLength);
            var url = Truncate(eventData.Url, InboxNotificationConsts.MaxUrlLength);
            var extraProperties = new ExtraPropertyDictionary();
            foreach (var dataProperty in eventData.Data)
            {
                extraProperties[dataProperty.Key] = dataProperty.Value;
            }

            var notifications = userIds
                .Select(userId => new InboxNotification(
                    GuidGenerator.Create(),
                    eventData.NotificationId,
                    userId,
                    title,
                    body,
                    (InboxNotificationSeverity)(int)eventData.Severity,
                    category,
                    source,
                    url,
                    extraProperties,
                    eventData.TenantId))
                .ToList();

            await NotificationRepository.InsertManyAsync(notifications, autoSave: true);

            var audits = notifications
                .Select(notification => new ChannelMessageAudit(
                    GuidGenerator.Create(),
                    eventData.NotificationId,
                    NotificationChannels.InApp,
                    ChannelMessageAuditState.Delivered,
                    eventData.TenantId,
                    notification.UserId,
                    recipientAddress: notification.UserId.ToString(),
                    source: source,
                    category: category,
                    renderedSubject: title,
                    renderedContent: body,
                    extraProperties: extraProperties))
                .ToList();

            await AuditManager.InsertManyDeliveredAsync(audits);

            await TryLinkCategoryTagAsync(eventData.NotificationId, category);

            foreach (var notification in notifications)
            {
                var unreadCount = await NotificationRepository.GetUnreadCountAsync(notification.UserId);
                await RealTimeNotifier.NotifyAsync(notification, unreadCount);
            }
        }
    }

    /// <summary>
    /// Stores one owner-only host notification without creating a generic channel audit copy.
    /// </summary>
    public virtual async Task<bool> CreateSensitiveAsync(
        Guid notificationId,
        Guid userId,
        string title,
        string? body,
        InboxNotificationSeverity severity,
        string? category,
        string? source,
        string? url,
        CancellationToken cancellationToken = default)
    {
        using (CurrentTenant.Change(null))
        {
            if (await NotificationRepository.ExistsAsync(
                    notificationId,
                    userId,
                    cancellationToken))
            {
                return false;
            }

            var notification = new InboxNotification(
                GuidGenerator.Create(),
                notificationId,
                userId,
                Truncate(title, InboxNotificationConsts.MaxTitleLength)!,
                Truncate(body, InboxNotificationConsts.MaxBodyLength),
                severity,
                Truncate(category, InboxNotificationConsts.MaxCategoryLength),
                Truncate(source, InboxNotificationConsts.MaxSourceLength),
                Truncate(url, InboxNotificationConsts.MaxUrlLength),
                tenantId: null);

            await NotificationRepository.InsertAsync(
                notification,
                autoSave: true,
                cancellationToken: cancellationToken);

            await TryLinkCategoryTagAsync(notificationId, notification.Category);

            var unreadCount = await NotificationRepository.GetUnreadCountAsync(
                userId,
                cancellationToken);
            await RealTimeNotifier.NotifyAsync(notification, unreadCount);

            return true;
        }
    }

    /// <summary>
    /// Marks a single notification as read and pushes the updated unread count.
    /// </summary>
    public virtual async Task MarkAsReadAsync(InboxNotification notification)
    {
        if (notification.IsRead)
        {
            return;
        }

        notification.MarkAsRead();
        await NotificationRepository.UpdateAsync(notification, autoSave: true);

        var unreadCount = await NotificationRepository.GetUnreadCountAsync(notification.UserId);
        await RealTimeNotifier.NotifyUnreadCountAsync(notification.UserId, unreadCount);
    }

    /// <summary>
    /// Marks all notifications of a user as read and pushes the updated unread count.
    /// </summary>
    public virtual async Task MarkAllAsReadAsync(Guid userId)
    {
        await NotificationRepository.MarkAllAsReadAsync(userId);
        await RealTimeNotifier.NotifyUnreadCountAsync(userId, 0);
    }

    /// <summary>
    /// Ensures a category tag exists in the inbox tag scope and links it to the
    /// notification correlation id. Tagging failures never break notification delivery.
    /// </summary>
    protected virtual async Task TryLinkCategoryTagAsync(Guid notificationId, string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return;
        }

        try
        {
            await CategoryTagService.LinkCategoryAsync(notificationId, category);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "Failed to link category tag '{Category}' for inbox notification {NotificationId}.",
                category,
                notificationId);
        }
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (value == null)
        {
            return null;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
