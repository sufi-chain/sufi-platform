using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Localization;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// SignalR-backed real-time notifier; pushes inbox updates to the recipient's connections.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IInboxRealTimeNotifier))]
public class SignalRInboxRealTimeNotifier : IInboxRealTimeNotifier, ITransientDependency
{
    protected IHubContext<InboxHub, IInboxHubClient> HubContext { get; }
    protected IStringLocalizerFactory StringLocalizerFactory { get; }

    public SignalRInboxRealTimeNotifier(
        IHubContext<InboxHub, IInboxHubClient> hubContext,
        IStringLocalizerFactory stringLocalizerFactory)
    {
        HubContext = hubContext;
        StringLocalizerFactory = stringLocalizerFactory;
    }

    public virtual Task NotifyAsync(InboxNotification notification, long unreadCount)
    {
        var dto = new InboxNotificationDto
        {
            Id = notification.Id,
            NotificationId = notification.NotificationId,
            Title = notification.Title,
            Body = notification.Body,
            Severity = notification.Severity,
            Category = notification.Category,
            Source = notification.Source,
            Url = notification.Url,
            IsRead = notification.IsRead,
            ReadTime = notification.ReadTime,
            CreationTime = notification.CreationTime
        };

        foreach (var extraProperty in notification.ExtraProperties)
        {
            dto.ExtraProperties[extraProperty.Key] = extraProperty.Value;
        }

        InboxTicketingNotificationPresentation.ApplyDisplay(dto, StringLocalizerFactory);
        InboxSaasNotificationPresentation.ApplyDisplay(dto, StringLocalizerFactory);

        return HubContext.Clients
            .User(notification.UserId.ToString())
            .NotificationReceived(dto, unreadCount);
    }

    public virtual Task NotifyUnreadCountAsync(Guid userId, long unreadCount)
    {
        return HubContext.Clients
            .User(userId.ToString())
            .UnreadCountChanged(unreadCount);
    }

}
