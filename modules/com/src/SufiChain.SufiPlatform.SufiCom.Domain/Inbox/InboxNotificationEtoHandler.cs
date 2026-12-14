using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Receives inbox notification events published by any module via
/// INotificationPublisher and stores them in the inbox.
/// </summary>
public class InboxNotificationEtoHandler :
    IDistributedEventHandler<InboxNotificationEto>,
    ITransientDependency
{
    private readonly InboxNotificationManager _notificationManager;
    private readonly IDistributedEventIdempotencyStore _idempotencyStore;
    private readonly ILogger<InboxNotificationEtoHandler> _logger;

    public InboxNotificationEtoHandler(
        InboxNotificationManager notificationManager,
        IDistributedEventIdempotencyStore idempotencyStore,
        ILogger<InboxNotificationEtoHandler> logger)
    {
        _notificationManager = notificationManager;
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(InboxNotificationEto eventData)
    {
        if (eventData.Id != Guid.Empty &&
            !await _idempotencyStore.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            _logger.LogDebug(
                "Skipping duplicate inbox notification {NotificationId} (EventId={EventId})",
                eventData.NotificationId,
                eventData.Id);
            return;
        }

        _logger.LogDebug(
            "Received inbox notification {NotificationId} from '{Source}' for tenant {TenantId}",
            eventData.NotificationId,
            eventData.Source,
            eventData.TenantId);

        await _notificationManager.CreateFromEventAsync(eventData);
    }
}
