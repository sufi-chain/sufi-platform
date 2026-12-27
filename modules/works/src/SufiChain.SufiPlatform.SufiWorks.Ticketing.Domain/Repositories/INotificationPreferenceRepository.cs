using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface INotificationPreferenceRepository : IRepository<NotificationPreference, Guid>
{
    Task<List<NotificationPreference>> GetListAsync(
        Guid? tenantId,
        Guid? projectId,
        CancellationToken cancellationToken = default);

    Task<NotificationPreference?> FindAsync(
        Guid? tenantId,
        Guid? projectId,
        string eventName,
        CancellationToken cancellationToken = default);

    Task DeleteByScopeAsync(
        Guid? tenantId,
        Guid? projectId,
        CancellationToken cancellationToken = default);
}
