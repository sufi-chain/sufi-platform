using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Admin-facing service that composes and sends multi-channel notifications
/// through the platform INotificationPublisher pipeline, and exposes aggregate
/// delivery/receipt statistics for the dashboard.
/// </summary>
public interface INotificationComposerAppService : IApplicationService
{
    /// <summary>
    /// Sends a composed notification across the selected channels.
    /// Recipients may be specific users (InApp), emails (Email) or phones (Sms/Voice).
    /// </summary>
    Task<SendNotificationResultDto> SendAsync(SendNotificationInput input);

    /// <summary>Recipient sources the current user is allowed to search. Empty when none are composed.</summary>
    Task<List<string>> GetRecipientSourceNamesAsync();

    /// <summary>Paged search of one recipient source. Returns an empty page when the source is missing.</summary>
    Task<NotificationRecipientSearchResult> SearchRecipientsAsync(SearchNotificationRecipientsInput input);

    /// <summary>
    /// Renders a template preview for the composer without sending anything.
    /// </summary>
    Task<NotificationPreviewDto> PreviewAsync(NotificationPreviewInput input);

    /// <summary>
    /// Aggregate delivery and receipt statistics for the dashboard.
    /// </summary>
    Task<NotificationDashboardDto> GetDashboardAsync(NotificationDashboardInput input);
}
