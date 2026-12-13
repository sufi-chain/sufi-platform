using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class AutomationRules : TicketingComponentBase
{
    private static Guid? OptionalUser(string? value) => Guid.TryParse(value, out var id) ? id : null;

    private static Task SetUserAsync(Action<string?> assign, Guid? id)
    {
        assign(id?.ToString());
        return Task.CompletedTask;
    }

    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private ITicketAutomationRuleAppService AppService => LazyGetRequiredService(ref _appService);
    private ITicketAutomationRuleAppService? _appService;

    private IReadOnlyList<TicketAutomationRuleDto> _items = Array.Empty<TicketAutomationRuleDto>();
    private IReadOnlyList<TicketAutomationRuleRunDto> _runs = Array.Empty<TicketAutomationRuleRunDto>();
    private bool _dialogOpen;
    private bool _logOpen;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private CreateTicketAutomationRuleDto _edit = new();
    private string? _fromStatus;
    private string? _toStatus;
    private int _interval = 60;
    private List<ActionRow> _actions = new();

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Menu:TicketingAutomationRules"];
        (PageLayout as IPageTrail).SetEntity(null);
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await AppService.GetListAsync(new GetTicketAutomationRulesInput
            {
                TenantGlobalOnly = true,
                MaxResultCount = 200,
                SkipCount = 0,
                Sorting = "SortOrder"
            });
            _items = result.Items;
        }, LoadingKeys.Load);
    }

    private Task OpenCreateAsync()
    {
        _isCreate = true;
        _editId = Guid.Empty;
        _edit = new CreateTicketAutomationRuleDto
        {
            IsEnabled = true,
            Trigger = TicketAutomationTriggerKind.Created,
            Conditions = new List<TicketAutomationConditionDto>()
        };
        _actions = new List<ActionRow> { new() };
        _fromStatus = null;
        _toStatus = null;
        _interval = 60;
        _close.Capture(EditSnapshot());
        (PageLayout as IPageTrail).SetEntity(L["Ticketing:AutomationNew"]);
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private Task OpenEditAsync(TicketAutomationRuleDto item)
    {
        _isCreate = false;
        _editId = item.Id;
        _edit = new CreateTicketAutomationRuleDto
        {
            Name = item.Name,
            Description = item.Description,
            IsEnabled = item.IsEnabled,
            Trigger = item.Trigger,
            ChangedField = item.ChangedField,
            SortOrder = item.SortOrder,
            ProjectId = null,
            Conditions = item.Conditions.Select(condition => new TicketAutomationConditionDto
            {
                Field = condition.Field,
                Operator = condition.Operator,
                Value = condition.Value
            }).ToList()
        };
        _fromStatus = item.FromWorkflowStatusId?.ToString();
        _toStatus = item.ToWorkflowStatusId?.ToString();
        _interval = item.ScheduleIntervalMinutes ?? 60;
        _actions = item.Actions.Select(ActionRow.From).ToList();
        if (_actions.Count == 0)
        {
            _actions.Add(new ActionRow());
        }

        _close.Capture(EditSnapshot());
        (PageLayout as IPageTrail).SetEntity(item.Name);
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private async Task SaveAsync()
    {
        if (!TryBuild(out var input))
        {
            await Message.WarnAsync(L["Ticketing:AutomationInvalid"]);
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            if (_isCreate)
            {
                await AppService.CreateAsync(input);
            }
            else
            {
                await AppService.UpdateAsync(_editId, new UpdateTicketAutomationRuleDto
                {
                    Name = input.Name,
                    Description = input.Description,
                    IsEnabled = input.IsEnabled,
                    ProjectId = null,
                    Trigger = input.Trigger,
                    FromWorkflowStatusId = input.FromWorkflowStatusId,
                    ToWorkflowStatusId = input.ToWorkflowStatusId,
                    ChangedField = input.ChangedField,
                    ScheduleIntervalMinutes = input.ScheduleIntervalMinutes,
                    SortOrder = input.SortOrder,
                    Conditions = input.Conditions,
                    Actions = input.Actions
                });
            }

            _dialogOpen = false;
            (PageLayout as IPageTrail).SetEntity(null);
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private bool TryBuild(out CreateTicketAutomationRuleDto input)
    {
        input = _edit;
        input.ProjectId = null;
        input.ScheduleIntervalMinutes = _interval;
        input.FromWorkflowStatusId = ParseGuid(_fromStatus);
        input.ToWorkflowStatusId = ParseGuid(_toStatus);
        if ((_fromStatus is { Length: > 0 } && input.FromWorkflowStatusId == null) ||
            (_toStatus is { Length: > 0 } && input.ToWorkflowStatusId == null))
        {
            return false;
        }

        input.Actions = new List<TicketAutomationActionDto>();
        foreach (var action in _actions)
        {
            if (!action.TryMap(out var dto))
            {
                return false;
            }

            input.Actions.Add(dto);
        }

        return input.Actions.Count > 0 && !string.IsNullOrWhiteSpace(input.Name);
    }

    private async Task DeleteAsync(Guid id)
    {
        if (!await Message.ConfirmAsync(L["AreYouSure"]))
        {
            return;
        }

        await AppService.DeleteAsync(id);
        await Message.SuccessAsync(L["DeletedSuccessfully"]);
        await LoadAsync();
    }

    private async Task OpenLogAsync(TicketAutomationRuleDto item)
    {
        _runs = await AppService.GetRunsAsync(item.Id);
        (PageLayout as IPageTrail).SetEntity(item.Name);
        _logOpen = true;
    }

    private Task RefreshAsync() => LoadAsync();

    private void AddCondition()
    {
        if (_edit.Conditions.Count >= 8)
        {
            return;
        }

        _edit.Conditions.Add(new TicketAutomationConditionDto());
    }

    private void RemoveCondition(TicketAutomationConditionDto condition) => _edit.Conditions.Remove(condition);

    private void AddAction()
    {
        if (_actions.Count >= 8)
        {
            return;
        }

        _actions.Add(new ActionRow());
    }

    private void RemoveAction(ActionRow action) => _actions.Remove(action);

    private Task OnTriggerChanged(string? value)
    {
        _edit.Trigger = Enum.Parse<TicketAutomationTriggerKind>(value ?? nameof(TicketAutomationTriggerKind.Created));
        return Task.CompletedTask;
    }

    private Task OnChangedField(string? value)
    {
        _edit.ChangedField = Enum.Parse<TicketAutomationField>(value ?? nameof(TicketAutomationField.Priority));
        return Task.CompletedTask;
    }

    private bool IsDirty => _close.IsDirty(EditSnapshot());

    private string EditSnapshot() =>
        string.Join('|', _edit.Name, _edit.Description, _edit.Trigger, _edit.IsEnabled, _edit.SortOrder, _fromStatus, _toStatus, _interval, _edit.Conditions.Count, _actions.Count);

    private Task<bool> ConfirmDiscardAsync() => Message.ConfirmAsync(L["Ticketing:DiscardUnsavedChanges"]);

    private Task OnDialogOpenChangedAsync(bool open) =>
        _close.HandleOpenChangedAsync(
            open,
            IsDirty,
            ConfirmDiscardAsync,
            value =>
            {
                _dialogOpen = value;
                if (!value)
                {
                    (PageLayout as IPageTrail).SetEntity(null);
                }
            },
            () => InvokeAsync(StateHasChanged));

    private Task RequestCloseAsync() =>
        _close.RequestCloseAsync(IsDirty, ConfirmDiscardAsync, () =>
        {
            _dialogOpen = false;
            (PageLayout as IPageTrail).SetEntity(null);
        });

    private Task OnLogOpenChanged(bool open)
    {
        _logOpen = open;
        if (!open)
        {
            (PageLayout as IPageTrail).SetEntity(null);
        }

        return Task.CompletedTask;
    }

    private static Guid? ParseGuid(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : Guid.TryParse(text, out var id) ? id : null;

    private sealed class ActionRow
    {
        public TicketAutomationActionKind Kind { get; set; } = TicketAutomationActionKind.Comment;
        public string? ToStatusId { get; set; }
        public string? AssigneeUserId { get; set; }
        public string? CommentBody { get; set; }
        public bool CommentIsInternal { get; set; } = true;
        public TicketAutomationField SetField { get; set; } = TicketAutomationField.Priority;
        public string? SetFieldValue { get; set; }
        public TicketAutomationNotifyAudience NotifyAudience { get; set; }
        public string? NotifyUserId { get; set; }
        public string? NotifyMessage { get; set; }

        public static ActionRow From(TicketAutomationActionDto dto) => new()
        {
            Kind = dto.Kind,
            ToStatusId = dto.ToWorkflowStatusId?.ToString(),
            AssigneeUserId = dto.AssigneeUserId?.ToString(),
            CommentBody = dto.CommentBody,
            CommentIsInternal = dto.CommentIsInternal,
            SetField = dto.SetField ?? TicketAutomationField.Priority,
            SetFieldValue = dto.SetFieldValue,
            NotifyAudience = dto.NotifyAudience,
            NotifyUserId = dto.NotifyUserId?.ToString(),
            NotifyMessage = dto.NotifyMessage
        };

        public bool TryMap(out TicketAutomationActionDto dto)
        {
            var mapped = new TicketAutomationActionDto
            {
                Kind = Kind,
                CommentIsInternal = CommentIsInternal,
                SetField = SetField,
                SetFieldValue = SetFieldValue,
                NotifyAudience = NotifyAudience,
                CommentBody = CommentBody,
                NotifyMessage = NotifyMessage
            };
            if (!AssignGuid(ToStatusId, id => mapped.ToWorkflowStatusId = id) ||
                !AssignGuid(AssigneeUserId, id => mapped.AssigneeUserId = id) ||
                !AssignGuid(NotifyUserId, id => mapped.NotifyUserId = id))
            {
                dto = mapped;
                return false;
            }

            dto = mapped;
            return true;
        }

        private static bool AssignGuid(string? text, Action<Guid?> set)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                set(null);
                return true;
            }

            if (!Guid.TryParse(text, out var id))
            {
                return false;
            }

            set(id);
            return true;
        }
    }
}
