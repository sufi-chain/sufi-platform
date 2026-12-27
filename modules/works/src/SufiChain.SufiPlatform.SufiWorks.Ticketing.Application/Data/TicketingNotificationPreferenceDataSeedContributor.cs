using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

public class TicketingNotificationPreferenceDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly INotificationPreferenceRepository _repository;
    private readonly IGuidGenerator _guidGenerator;

    public TicketingNotificationPreferenceDataSeedContributor(
        INotificationPreferenceRepository repository,
        IGuidGenerator guidGenerator)
    {
        _repository = repository;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        var existing = await _repository.GetListAsync(context.TenantId, projectId: null);
        if (existing.Count > 0)
        {
            return;
        }

        foreach (var eventName in TicketingNotificationEventCatalog.All)
        {
            await _repository.InsertAsync(new NotificationPreference(
                _guidGenerator.Create(),
                context.TenantId,
                eventName,
                TicketingNotificationDefaultChannels.GetForEvent(eventName)), autoSave: true);
        }
    }
}
