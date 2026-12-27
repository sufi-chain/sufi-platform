using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// DB-backed notification preference provider. Resolves project override first,
/// then tenant-global row, then hardcoded MVP defaults.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(INotificationPreferenceProvider))]
public class DbNotificationPreferenceProvider : INotificationPreferenceProvider, ITransientDependency
{
    private readonly INotificationPreferenceRepository _repository;
    private readonly DefaultNotificationPreferenceProvider _fallbackProvider;
    private readonly ICurrentTenant _currentTenant;

    public DbNotificationPreferenceProvider(
        INotificationPreferenceRepository repository,
        DefaultNotificationPreferenceProvider fallbackProvider,
        ICurrentTenant currentTenant)
    {
        _repository = repository;
        _fallbackProvider = fallbackProvider;
        _currentTenant = currentTenant;
    }

    public virtual async Task<NotificationChannels> GetChannelsAsync(
        string eventName,
        Guid? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _currentTenant.Id;

        if (projectId.HasValue)
        {
            var projectPreference = await _repository.FindAsync(tenantId, projectId.Value, eventName, cancellationToken);
            if (projectPreference != null)
            {
                return NotificationChannelMapper.ToFramework(projectPreference.Channels);
            }
        }

        var globalPreference = await _repository.FindAsync(tenantId, projectId: null, eventName, cancellationToken);
        if (globalPreference != null)
        {
            return NotificationChannelMapper.ToFramework(globalPreference.Channels);
        }

        return await _fallbackProvider.GetChannelsAsync(eventName, projectId, cancellationToken);
    }
}
