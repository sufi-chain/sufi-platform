using System;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.Calendar.Calendars;

public class CalendarShareCleanup : ILocalEventHandler<EntityDeletedEventData<Calendar>>, ITransientDependency
{
    private readonly IRepository<CalendarShare, Guid> _shareRepository;

    public CalendarShareCleanup(IRepository<CalendarShare, Guid> shareRepository)
    {
        _shareRepository = shareRepository;
    }

    public virtual async Task HandleEventAsync(EntityDeletedEventData<Calendar> eventData)
    {
        await DeleteForCalendarAsync(eventData.Entity.Id);
    }

    public virtual Task DeleteForCalendarAsync(Guid calendarId)
    {
        return _shareRepository.DeleteAsync(x => x.CalendarId == calendarId, autoSave: true);
    }
}
