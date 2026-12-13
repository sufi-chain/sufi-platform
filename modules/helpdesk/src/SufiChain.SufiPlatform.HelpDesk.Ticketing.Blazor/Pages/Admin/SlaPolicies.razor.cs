using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Calendar.Availability;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class SlaPolicies : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected IAvailabilityCalendarAppService CalendarAvailabilityAppService { get; set; } = default!;

    private ISlaPolicyAppService SlaPolicyAppService => LazyGetRequiredService(ref _slaPolicyAppService);
    private ISlaPolicyAppService? _slaPolicyAppService;

    private IReadOnlyList<SlaPolicyDto> _items = Array.Empty<SlaPolicyDto>();
    private IReadOnlyDictionary<Guid, string> _calendarNames = new Dictionary<Guid, string>();
    private bool _dialogOpen;
    private int _dialogGeneration;
    private int? _pendingCloseGeneration;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private UpdateSlaPolicyDto _edit = new();
    private Guid _selectedCalendarId;
    private Guid? _categoryId;
    private List<TicketIntakeCategoryInput> _categories = [];
    private ITicketIntakeAppService Intake => LazyGetRequiredService(ref _intake);
    private ITicketIntakeAppService? _intake;
    private string CategoryKey => _categoryId?.ToString("D") ?? string.Empty;

    private Task OnCategoryChanged(string? value)
    {
        _categoryId = Guid.TryParse(value, out var id) ? id : null;
        return Task.CompletedTask;
    }
    private TicketPriority _targetPriority = TicketPriority.Normal;
    private int _targetResponseMinutes = SlaTargetInputEditor.DefaultResponseMinutes;
    private int _targetResolutionMinutes = SlaTargetInputEditor.DefaultResolutionMinutes;

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingSlaPolicies"];
        }
        if (HelpDeskProjectId is Guid projectId)
        {
            var settings = await Intake.GetSettingsAsync(projectId);
            _categories = settings.Categories;
        }

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var policiesTask = SlaPolicyAppService.GetListAsync(new GetSlaPoliciesInput
            {
                TenantGlobalOnly = true,
                MaxResultCount = 1000,
                SkipCount = 0,
                Sorting = "Name"
            });
            var calendarsTask = CalendarAvailabilityAppService.GetMyVisibleCalendarsAsync();

            await Task.WhenAll(policiesTask, calendarsTask);

            _items = (await policiesTask).Items;
            _calendarNames = (await calendarsTask).Items.ToDictionary(calendar => calendar.Id, calendar => calendar.Name);
        }, LoadingKeys.Load);
    }

    private string GetCalendarName(Guid calendarId) =>
        _calendarNames.TryGetValue(calendarId, out var name) ? name : calendarId.ToString();

    private Task OpenCreateAsync()
    {
        _isCreate = true;
        _editId = Guid.Empty;
        _edit = new UpdateSlaPolicyDto
        {
            ProjectId = null,
            AtRiskPercent = 80,
            IsActive = true,
            Targets = new List<SlaTargetInputDto>()
        };
        _selectedCalendarId = Guid.Empty;
        _categoryId = null;
        ResetTargetFields();
        _close.Capture(EditSnapshot());
        return OpenDialogAsync();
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
            ProjectId = null,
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
        _categoryId = item.CategoryId;
        LoadTargetFields();
        _close.Capture(EditSnapshot());
        return OpenDialogAsync();
    }

    private Task OpenDialogAsync()
    {
        // One dialog stays mounted. A close that already started captured the previous
        // generation and cannot clear this open.
        _dialogGeneration++;
        _dialogOpen = true;
        StateHasChanged();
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
            await Message.ErrorAsync(L["Ticketing:Calendar"]);
            return;
        }

        _edit.CalendarId = _selectedCalendarId;
        _edit.ProjectId = null;
        _edit.CategoryId = _categoryId;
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
                    ProjectId = null,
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

    private async Task RefreshAsync()
    {
        await LoadAsync();
    }

    private Task OnSelectedCalendarChangedAsync(Guid calendarId)
    {
        var adoptingDefault = _selectedCalendarId == Guid.Empty && calendarId != Guid.Empty && !IsDirty;
        _selectedCalendarId = calendarId;
        if (adoptingDefault)
        {
            _close.Capture(EditSnapshot());
        }

        return Task.CompletedTask;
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
            _categoryId,
            _edit.AtRiskPercent,
            _edit.IsActive,
            _targetPriority,
            _targetResponseMinutes,
            _targetResolutionMinutes,
            targets);
    }

    private Task<bool> ConfirmDiscardAsync() =>
        Message.ConfirmAsync(L["Ticketing:DiscardUnsavedChanges"]);

    // Header close runs before SbDialog awaits dialog.close(). Keep that generation
    // so the later OpenChanged(false) cannot clear an open that started after it.
    private void ArmDialogClose()
    {
        _pendingCloseGeneration ??= _dialogGeneration;
    }

    private int TakeCloseGeneration()
    {
        var generation = _pendingCloseGeneration ?? _dialogGeneration;
        _pendingCloseGeneration = null;
        return generation;
    }

    private void SetDialogOpen(int generation, bool open)
    {
        if (!open && generation != _dialogGeneration)
        {
            return;
        }

        _dialogOpen = open;
    }

    private Task OnDialogOpenChangedAsync(bool open)
    {
        var generation = open ? _dialogGeneration : TakeCloseGeneration();
        return _close.HandleOpenChangedAsync(
            open,
            IsDirty,
            ConfirmDiscardAsync,
            value => SetDialogOpen(generation, value),
            () => InvokeAsync(StateHasChanged));
    }

    private Task RequestCloseAsync()
    {
        var generation = _dialogGeneration;
        return _close.RequestCloseAsync(IsDirty, ConfirmDiscardAsync, () => SetDialogOpen(generation, false));
    }
}
