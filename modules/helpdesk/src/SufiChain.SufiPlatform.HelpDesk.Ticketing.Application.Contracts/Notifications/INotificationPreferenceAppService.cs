using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Notifications;

public interface INotificationPreferenceAppService : IApplicationService
{
    Task<NotificationPreferenceMatrixDto> GetMatrixAsync(GetNotificationPreferencesInput input);

    Task SaveMatrixAsync(SaveNotificationPreferenceMatrixDto input);

    Task ResetMatrixAsync(Guid? projectId);
}
