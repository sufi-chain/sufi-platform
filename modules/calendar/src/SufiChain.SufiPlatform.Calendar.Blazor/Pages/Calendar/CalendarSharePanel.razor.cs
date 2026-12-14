using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.Calendar.Localization;
using Volo.Abp;

namespace SufiChain.SufiPlatform.Calendar.Blazor.Pages.Calendar;

public partial class CalendarSharePanel
{
    [Parameter]
    public Guid CalendarId { get; set; }

    /// <summary>
    /// Public calendars can have no owner. Sharing is owner-only, so the panel does not call
    /// the service for those calendars (the service throws and used to crash the edit dialog).
    /// </summary>
    [Parameter]
    public Guid? OwnerUserId { get; set; }

    [Inject]
    protected ICalendarShareAppService CalendarShareAppService { get; set; } = default!;

    private readonly List<CalendarShareDto> _shares = [];

    private string _userIdText = string.Empty;

    private string? _error;

    protected override async Task OnParametersSetAsync()
    {
        if (CalendarId == Guid.Empty)
        {
            _shares.Clear();
            return;
        }

        if (!OwnerUserId.HasValue)
        {
            _shares.Clear();
            _error = L["ShareNeedsOwner"];
            return;
        }

        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        try
        {
            var result = await CalendarShareAppService.GetListAsync(CalendarId);
            _shares.Clear();
            _shares.AddRange(result.Items);
            _error = null;
        }
        catch (BusinessException exception)
        {
            _shares.Clear();
            _error = L[exception.Code ?? "CalendarNotAccessible"];
        }
    }

    private async Task GrantAsync()
    {
        _error = null;
        if (!Guid.TryParse(_userIdText, out var userId) || userId == Guid.Empty)
        {
            _error = L["InvalidShareUserId"];
            return;
        }

        try
        {
            await CalendarShareAppService.GrantAsync(CalendarId, new GrantCalendarShareInput { UserId = userId });
            _userIdText = string.Empty;
            await ReloadAsync();
        }
        catch (BusinessException exception)
        {
            _error = L[exception.Code ?? "CalendarShareReadOnly"];
        }
    }

    private async Task RevokeAsync(CalendarShareDto share)
    {
        _error = null;
        try
        {
            await CalendarShareAppService.RevokeAsync(CalendarId, share.Id);
            await ReloadAsync();
        }
        catch (BusinessException exception)
        {
            _error = L[exception.Code ?? "CalendarNotAccessible"];
        }
    }
}
