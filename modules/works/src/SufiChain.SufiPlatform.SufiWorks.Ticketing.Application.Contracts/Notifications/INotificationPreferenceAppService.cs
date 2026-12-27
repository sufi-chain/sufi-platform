using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

public interface INotificationPreferenceAppService : IApplicationService
{
    Task<NotificationPreferenceMatrixDto> GetMatrixAsync(GetNotificationPreferencesInput input);

    Task SaveMatrixAsync(SaveNotificationPreferenceMatrixDto input);

    Task ResetMatrixAsync(Guid? projectId);
}
