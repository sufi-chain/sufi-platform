using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Calendar.Permissions;
using SufiChain.SufiPlatform.Users;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.Calendar.Calendars;

[Authorize(CalendarPermissions.Calendars.Share)]
public class CalendarShareAppService : SufiApplicationService, ICalendarShareAppService
{
    private readonly IRepository<CalendarShare, Guid> _shareRepository;
    private readonly ICalendarRepository _calendarRepository;
    private readonly IExternalUserLookupServiceProvider _userLookup;

    public CalendarShareAppService(
        IRepository<CalendarShare, Guid> shareRepository,
        ICalendarRepository calendarRepository,
        IExternalUserLookupServiceProvider userLookup)
    {
        _shareRepository = shareRepository;
        _calendarRepository = calendarRepository;
        _userLookup = userLookup;
    }

    public virtual async Task<ListResultDto<CalendarShareDto>> GetListAsync(Guid calendarId)
    {
        await RequireShareManagerAsync(calendarId);
        var query = await _shareRepository.GetQueryableAsync();
        var shares = await AsyncExecuter.ToListAsync(query.Where(x => x.CalendarId == calendarId));
        return new ListResultDto<CalendarShareDto>(shares.Select(ToDto).ToList());
    }

    public virtual async Task<CalendarShareDto> GrantAsync(Guid calendarId, GrantCalendarShareInput input)
    {
        var calendar = await RequireShareManagerAsync(calendarId);
        if (input.UserId == Guid.Empty)
        {
            throw new BusinessException(CalendarErrorCodes.UserRequired);
        }

        await EnsureUserInCurrentTenantAsync(input.UserId);

        var query = await _shareRepository.GetQueryableAsync();
        var existing = await AsyncExecuter.FirstOrDefaultAsync(
            query.Where(x => x.CalendarId == calendarId && x.UserId == input.UserId));
        if (existing != null)
        {
            return ToDto(existing);
        }

        var share = new CalendarShare(GuidGenerator.Create(), calendar.TenantId, calendarId, input.UserId);
        await _shareRepository.InsertAsync(share, autoSave: true);
        return ToDto(share);
    }

    public virtual async Task RevokeAsync(Guid calendarId, Guid shareId)
    {
        var calendar = await RequireShareManagerAsync(calendarId);
        var share = await _shareRepository.FindAsync(shareId);
        if (share == null || share.CalendarId != calendarId || share.TenantId != calendar.TenantId)
        {
            throw new BusinessException(CalendarErrorCodes.CalendarNotAccessible);
        }

        await _shareRepository.DeleteAsync(share, autoSave: true);
    }

    private async Task<Calendar> RequireShareManagerAsync(Guid calendarId)
    {
        var calendar = await _calendarRepository.FindAsync(calendarId);
        if (calendar == null || calendar.TenantId != CurrentTenant.Id)
        {
            throw new BusinessException(CalendarErrorCodes.CalendarNotAccessible);
        }

        // No calendar manage-all permission exists. Only the owner may list, grant, or revoke shares.
        if (!calendar.OwnerUserId.HasValue || calendar.OwnerUserId != CurrentUser.Id)
        {
            throw new BusinessException(CalendarErrorCodes.CalendarNotAccessible);
        }

        return calendar;
    }

    private async Task EnsureUserInCurrentTenantAsync(Guid userId)
    {
        var user = await _userLookup.FindByIdAsync(userId);
        if (user == null || user.TenantId != CurrentTenant.Id)
        {
            throw new BusinessException(CalendarErrorCodes.CalendarShareUserNotInTenant);
        }
    }

    private static CalendarShareDto ToDto(CalendarShare share) => new()
    {
        Id = share.Id,
        CalendarId = share.CalendarId,
        UserId = share.UserId
    };
}
