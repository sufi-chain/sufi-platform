using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.Calendar.Permissions;
using Volo.Abp;
using Volo.Abp.Linq;

namespace SufiChain.SufiPlatform.Calendar.FreeBusy;

public class FreeBusyAppService : SufiApplicationService, IFreeBusyAppService
{
    private readonly IFreeBusyService _freeBusyService;
    private readonly ICalendarRepository _calendarRepository;
    private readonly CalendarShareGuard _shareGuard;
    private readonly IAsyncQueryableExecuter _asyncExecuter;

    public FreeBusyAppService(
        IFreeBusyService freeBusyService,
        ICalendarRepository calendarRepository,
        CalendarShareGuard shareGuard,
        IAsyncQueryableExecuter asyncExecuter)
    {
        _freeBusyService = freeBusyService;
        _calendarRepository = calendarRepository;
        _shareGuard = shareGuard;
        _asyncExecuter = asyncExecuter;
    }

    public virtual async Task<FreeBusyResultDto> GetFreeBusyAsync(GetFreeBusyInput input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Default);
        await EnsureVisibleCalendarsAsync(input.CalendarIds);
        return FreeBusyDtoMapper.ToDto(await _freeBusyService.GetFreeBusyAsync(input.CalendarIds, input.FromUtc, input.ToUtc));
    }

    public virtual async Task<ListResultDto<FreeBusySlotDto>> FindAvailableSlotsAsync(FindAvailableSlotsInput input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Default);
        await EnsureVisibleCalendarsAsync(input.CalendarIds);
        var result = await _freeBusyService.GetFreeBusyAsync(input.CalendarIds, input.FromUtc, input.ToUtc);
        var slots = result.FreeSlots
            .Where(x => x.EndUtc - x.StartUtc >= input.Duration)
            .Select(FreeBusyDtoMapper.ToDto)
            .ToList();
        return new ListResultDto<FreeBusySlotDto>(slots);
    }

    protected virtual async Task EnsureVisibleCalendarsAsync(IReadOnlyList<Guid> calendarIds)
    {
        if (calendarIds.Count == 0)
        {
            return;
        }

        var query = await _calendarRepository.GetQueryableAsync();
        var sharedCalendarIds = await _shareGuard.GetSharedCalendarIdsAsync();
        var userId = CurrentUser.Id;
        foreach (var calendarId in calendarIds.Distinct())
        {
            var canSee = await _asyncExecuter.AnyAsync(query.Where(x =>
                x.Id == calendarId &&
                (x.Kind == CalendarKind.Default ||
                 x.Kind == CalendarKind.Public ||
                 !x.OwnerUserId.HasValue ||
                 (userId.HasValue && x.OwnerUserId == userId.Value) ||
                 sharedCalendarIds.Contains(x.Id))));
            if (!canSee)
            {
                throw new BusinessException(CalendarErrorCodes.CalendarNotAccessible);
            }
        }
    }
}
