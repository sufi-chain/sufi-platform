using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Calendar.Availability;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.ProjectSettings;

public partial class TicketingSlaPoliciesTab
{
    private static class LoadingKeys
    {
        public const string Load = "load-sla";
        public const string Save = "save-sla";
    }

    [Parameter] public Guid ProjectId { get; set; }

    [Inject] protected IAvailabilityCalendarAppService CalendarAvailabilityAppService { get; set; } = default!;

    private ISlaPolicyAppService SlaPolicyAppService => LazyGetRequiredService(ref _slaPolicyAppService);
    private ISlaPolicyAppService? _slaPolicyAppService;

    private IReadOnlyList<SlaPolicyDto> _items = Array.Empty<SlaPolicyDto>();
    private bool _loaded;
    private bool _loadFailed;
    private IReadOnlyList<CalendarLookupDto> _workCalendars = [];
    private Guid _defaultWorkCalendarId;
    private bool _calendarRequired;
    private IReadOnlyDictionary<Guid, string> _calendarNames = new Dictionary<Guid, string>();
    private bool _dialogOpen;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private UpdateSlaPolicyDto _edit = new();
    private Guid _selectedCalendarId;
    private TicketPriority _targetPriority = TicketPriority.Normal;
    private int _targetResponseMinutes = SlaTargetInputEditor.DefaultResponseMinutes;
    private int _targetResolutionMinutes = SlaTargetInputEditor.DefaultResolutionMinutes;

    protected override async Task OnParametersSetAsync()
    {
        if (ProjectId != Guid.Empty)
        {
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var failed = false;
        try
        {
            var policiesTask = SlaPolicyAppService.GetListAsync(new GetSlaPoliciesInput
            {
                ProjectId = ProjectId,
                MaxResultCount = 1000,
                SkipCount = 0,
                Sorting = "Name"
            });
            var defaultCalendarsTask = CalendarAvailabilityAppService.GetLookupAsync(CalendarKind.Default);
            var publicCalendarsTask = CalendarAvailabilityAppService.GetLookupAsync(CalendarKind.Public);
            var tenantDefaultTask = CalendarAvailabilityAppService.GetDefaultAsync(CalendarKind.Default);

            await Task.WhenAll(policiesTask, defaultCalendarsTask, publicCalendarsTask, tenantDefaultTask);

            _items = (await policiesTask).Items;
            _workCalendars = MergeWorkCalendars((await defaultCalendarsTask).Items, (await publicCalendarsTask).Items);
            _calendarNames = _workCalendars.ToDictionary(calendar => calendar.Id, calendar => calendar.Name);
            _defaultWorkCalendarId = ResolveDefaultWorkCalendar(await tenantDefaultTask, _workCalendars);
        }
        catch (Exception exception)
        {
            failed = true;
            Logger.LogWarning(exception, "SLA policies could not be loaded for {ProjectId}.", ProjectId);
        }
        finally
        {
            _loaded = true;
            _loadFailed = failed;
        }
    }

    private string GetCalendarName(Guid calendarId) =>
        _calendarNames.TryGetValue(calendarId, out var name) ? name : calendarId.ToString();

    private Task OpenCreateAsync()
    {
        _isCreate = true;
        _editId = Guid.Empty;
        _edit = new UpdateSlaPolicyDto
        {
            ProjectId = ProjectId,
            AtRiskPercent = 80,
            IsActive = true,
            Targets = new List<SlaTargetInputDto>()
        };
        _selectedCalendarId = _defaultWorkCalendarId;
        _calendarRequired = false;
        ResetTargetFields();
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private Task OpenEditAsync(SlaPolicyDto item)
    {
        _isCreate = false;
        _editId = item.Id;
        _edit = new UpdateSlaPolicyDto
        {
            Name = item.Name,
            CalendarId = item.CalendarId,
            AtRiskPercent = item.AtRiskPercent,
            ProjectId = ProjectId,
            CategoryId = item.CategoryId,
            IsActive = item.IsActive,
            Targets = item.Targets.Select(target => new SlaTargetInputDto
            {
                Priority = target.Priority,
                ResponseMinutes = target.ResponseMinutes,
                ResolutionMinutes = target.ResolutionMinutes
            }).ToList()
        };
        _selectedCalendarId = item.CalendarId;
        LoadTargetFields();
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private void OnTargetPriorityChanged(string? value)
    {
        ApplyVisibleTargetFields();
        _targetPriority = Enum.TryParse<TicketPriority>(value, out var priority)
            ? priority
            : TicketPriority.Normal;
        (_targetResponseMinutes, _targetResolutionMinutes) =
            SlaTargetInputEditor.Read(_edit.Targets, _targetPriority);
    }

    private void LoadTargetFields()
    {
        _targetPriority = SlaTargetInputEditor.SelectPriority(_edit.Targets);
        (_targetResponseMinutes, _targetResolutionMinutes) =
            SlaTargetInputEditor.Read(_edit.Targets, _targetPriority);
    }

    private void ResetTargetFields()
    {
        _targetPriority = TicketPriority.Normal;
        _targetResponseMinutes = SlaTargetInputEditor.DefaultResponseMinutes;
        _targetResolutionMinutes = SlaTargetInputEditor.DefaultResolutionMinutes;
    }

    private void ApplyVisibleTargetFields()
    {
        SlaTargetInputEditor.ApplyVisibleFields(
            _edit.Targets,
            _targetPriority,
            _targetResponseMinutes,
            _targetResolutionMinutes);
    }

    private string FormatTargets(SlaPolicyDto item)
    {
        if (item.Targets.Count == 0)
        {
            return L["Ticketing:NoTargetsYet"];
        }

        return string.Join(
            ", ",
            item.Targets
                .OrderBy(target => target.Priority)
                .Select(target =>
                    $"{L[$"TicketPriority:{target.Priority}"]}: {target.ResponseMinutes}/{target.ResolutionMinutes}"));
    }

    private void AddTarget()
    {
        _edit.Targets.RemoveAll(target => target.Priority == _targetPriority);
        _edit.Targets.Add(new SlaTargetInputDto
        {
            Priority = _targetPriority,
            ResponseMinutes = _targetResponseMinutes,
            ResolutionMinutes = _targetResolutionMinutes
        });
    }

    private async Task SaveAsync()
    {
        if (_selectedCalendarId == Guid.Empty)
        {
            _calendarRequired = true;
            return;
        }

        _calendarRequired = false;

        _edit.CalendarId = _selectedCalendarId;
        _edit.ProjectId = ProjectId;
        ApplyVisibleTargetFields();

        await ExecuteWithLoadingAsync(async () =>
        {
            if (_isCreate)
            {
                await SlaPolicyAppService.CreateAsync(new CreateSlaPolicyDto
                {
                    Name = _edit.Name,
                    CalendarId = _edit.CalendarId,
                    AtRiskPercent = _edit.AtRiskPercent,
                    ProjectId = ProjectId,
                    CategoryId = _edit.CategoryId,
                    Targets = _edit.Targets
                });
            }
            else
            {
                await SlaPolicyAppService.UpdateAsync(_editId, _edit);
            }

            _dialogOpen = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private async Task DeleteAsync(Guid id)
    {
        if (!await Message.ConfirmAsync(L["AreYouSure"]))
        {
            return;
        }

        await SlaPolicyAppService.DeleteAsync(id);
        await Message.SuccessAsync(L["DeletedSuccessfully"]);
        await LoadAsync();
    }

    private string CalendarSelection =>
        _selectedCalendarId == Guid.Empty ? string.Empty : _selectedCalendarId.ToString("D");

    private Task OnCalendarChanged(string? value)
    {
        _calendarRequired = false;
        var calendarId = Guid.TryParse(value, out var parsed) ? parsed : Guid.Empty;
        var adoptingDefault = _selectedCalendarId == Guid.Empty && calendarId != Guid.Empty && !IsDirty;
        _selectedCalendarId = calendarId;
        if (adoptingDefault)
        {
            _close.Capture(EditSnapshot());
        }

        return Task.CompletedTask;
    }

    private static List<CalendarLookupDto> MergeWorkCalendars(
        IEnumerable<CalendarLookupDto> defaults,
        IEnumerable<CalendarLookupDto> publics)
    {
        var merged = new List<CalendarLookupDto>();
        foreach (var calendar in defaults.Concat(publics))
        {
            if (calendar.Kind == CalendarKind.Personal || merged.Any(item => item.Id == calendar.Id))
            {
                continue;
            }

            merged.Add(calendar);
        }

        return merged;
    }

    private static Guid ResolveDefaultWorkCalendar(CalendarDto? tenantDefault, IReadOnlyList<CalendarLookupDto> workCalendars)
    {
        if (tenantDefault != null && workCalendars.Any(calendar => calendar.Id == tenantDefault.Id))
        {
            return tenantDefault.Id;
        }

        return workCalendars.FirstOrDefault(calendar => calendar.IsDefault)?.Id
            ?? workCalendars.FirstOrDefault()?.Id
            ?? Guid.Empty;
    }

    private bool IsDirty => _close.IsDirty(EditSnapshot());

    private string EditSnapshot()
    {
        var targets = string.Join(
            ",",
            (_edit.Targets ?? [])
                .OrderBy(target => target.Priority)
                .ThenBy(target => target.ResponseMinutes)
                .Select(target => $"{target.Priority}:{target.ResponseMinutes}:{target.ResolutionMinutes}"));
        return string.Join(
            '|',
            _edit.Name,
            _selectedCalendarId,
            _edit.AtRiskPercent,
            _edit.IsActive,
            _targetPriority,
            _targetResponseMinutes,
            _targetResolutionMinutes,
            targets);
    }

    private Task<bool> ConfirmDiscardAsync() =>
        Message.ConfirmAsync(L["Ticketing:DiscardUnsavedChanges"]);

    private Task OnDialogOpenChangedAsync(bool open) =>
        _close.HandleOpenChangedAsync(
            open,
            IsDirty,
            ConfirmDiscardAsync,
            value => _dialogOpen = value,
            () => InvokeAsync(StateHasChanged));

    private Task RequestCloseAsync() =>
        _close.RequestCloseAsync(IsDirty, ConfirmDiscardAsync, () => _dialogOpen = false);
}
