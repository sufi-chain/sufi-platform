using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sprints;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Tags.Tags;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Tickets;

public partial class TicketCreate : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Create = "create";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    [Parameter] public bool Compact { get; set; }

    [Parameter] public EventCallback OnClosed { get; set; }

    private ITicketAppService TicketAppService => LazyGetRequiredService(ref _ticketAppService);
    private ITicketAppService? _ticketAppService;
    private ITicketIntakeAppService IntakeAppService => LazyGetRequiredService(ref _intakeAppService);
    private ITicketIntakeAppService? _intakeAppService;
    private ITicketLabelAppService Labels => LazyGetRequiredService(ref _labels);
    private ITicketLabelAppService? _labels;
    private ITicketSprintAppService Sprints => LazyGetRequiredService(ref _sprints);
    private ITicketSprintAppService? _sprints;

    private CreateTicketInput _input = new();
    private string? _subject;
    private string? _description;
    private SbTextField<string>? _subjectField;
    private SbTextArea? _descriptionField;
    private string _priority = TicketPriority.Normal.ToString();
    private bool _canAssign;
    private string _assigneeId = string.Empty;
    private string _requesterId = string.Empty;
    private string _sprintId = string.Empty;
    private Guid? _organizationUnitId;
    private List<TagDto> _tags = [];
    private List<TicketSprintDto> _sprintsOpen = [];
    private string _issueTypeId = string.Empty;
    private string _parentId = string.Empty;
    private List<TicketCustomFieldValueDto> _issueFields = [];
    private IReadOnlyList<TicketAgentOptionDto> _assignees = [];
    [SupplyParameterFromQuery(Name = "projectId")]
    public Guid? ProjectId { get; set; }

    private Guid _selectedProjectId;
    private bool _intakePending;
    private readonly TicketIntakeProjectPicker _picker = new();
    private SbSaveFieldErrorSet _fieldErrors = SbSaveFieldErrorSet.Empty;
    private string? _descriptionError;

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded && !Compact)
        {
            PageLayout.Title = L["Ticketing:CreateTicket"];
        }
        await LoadAssigneeOptionsAsync();
        _picker.Apply(await IntakeAppService.GetProjectsAsync(), ProjectId ?? HelpDeskProjectId);
        CopyProject(clearDraft: false);
        await LoadSprintsAsync();
    }

    private async Task OnProjectChanged(string? value)
    {
        _picker.Change(value);
        CopyProject(clearDraft: true);
        // Paint issue type, team, and sprint before the sprint list returns.
        // Waiting for that call hid those fields until the next button click.
        await InvokeAsync(StateHasChanged);
        await LoadSprintsAsync();
    }

    private void CopyProject(bool clearDraft)
    {
        _selectedProjectId = _picker.SelectedProjectId;
        _input.ProjectId = _selectedProjectId == Guid.Empty ? null : _selectedProjectId;
        if (clearDraft)
        {
            _input.IntakeDraftId = null;
            _issueTypeId = string.Empty;
            _parentId = string.Empty;
            _issueFields = [];
        }
    }

    private Task OnIntakePending(bool pending)
    {
        _intakePending = pending;
        return Task.CompletedTask;
    }

    private Task OnIntakeDraft(Guid? draftId)
    {
        _input.IntakeDraftId = draftId;
        return Task.CompletedTask;
    }

    private async Task CreateAsync()
    {
        await CommitDraftAsync();
        _descriptionError = null;
        _fieldErrors = SbSaveFieldErrorSet.Empty;
        if (!_picker.AcceptsSelection())
        {
            return;
        }

        if (!AcceptsText())
        {
            return;
        }

        _input.Priority = Enum.Parse<TicketPriority>(_priority);

        await ExecuteWithLoadingAsync(async () =>
        {
            _input.RequesterUserId = Guid.TryParse(_requesterId, out var requesterId) ? requesterId : null;
            var ticket = await TicketAppService.CreateAsync(_input);
            if (_organizationUnitId is Guid organizationUnitId
                && await IsGrantedAsync(TicketingPermissions.Escalate))
            {
                await TicketAppService.ReferToOrganizationUnitAsync(ticket.Id, new ReferToOuInput
                {
                    TargetOrganizationUnitId = organizationUnitId
                });
            }

            if (_tags.Count > 0)
            {
                await Labels.SetNamesAsync(ticket.Id, new TicketLabelNamesInput
                {
                    Names = _tags.Select(tag => tag.Name).ToList()
                });
            }

            if (Guid.TryParse(_sprintId, out var sprintId)
                && await IsGrantedAsync(TicketingPermissions.ManageSprints))
            {
                await Sprints.AddTicketsAsync(sprintId, new SprintTicketIdsInput { TicketIds = [ticket.Id] });
            }

            await Message.SuccessAsync(L["Ticketing:Saved"]);
            NavigationManager.NavigateTo($"/panel/works/tickets/{ticket.Id}");
        }, LoadingKeys.Create);
    }

    private async Task CommitDraftAsync()
    {
        if (_subjectField != null)
        {
            _subject = await _subjectField.GetCommittedValueAsync();
        }

        if (_descriptionField != null)
        {
            _description = await _descriptionField.GetCommittedValueAsync();
        }

        _input.Subject = _subject ?? string.Empty;
        _input.Description = _description ?? string.Empty;
        _input.AssignedAgentId = Guid.TryParse(_assigneeId, out var assigneeId) ? assigneeId : null;
        _input.IssueTypeId = Guid.TryParse(_issueTypeId, out var issueTypeId) ? issueTypeId : null;
        _input.ParentTicketId = Guid.TryParse(_parentId, out var parentId) ? parentId : null;
        _input.CustomFields = _issueFields
            .Select(field => new TicketCustomFieldInput { FieldKey = field.FieldKey, Value = field.Value })
            .ToList();
    }

    private Guid? AssigneeUserId => Guid.TryParse(_assigneeId, out var id) ? id : null;

    private Task OnAssigneeUserChanged(Guid? value)
    {
        _assigneeId = value?.ToString("D") ?? string.Empty;
        return Task.CompletedTask;
    }

    private Guid? RequesterUserId => Guid.TryParse(_requesterId, out var id) ? id : null;

    private Task OnRequesterUserChanged(Guid? value)
    {
        _requesterId = value?.ToString("D") ?? string.Empty;
        return Task.CompletedTask;
    }

    private Task OnOrganizationUnitChanged(Guid? value)
    {
        _organizationUnitId = value;
        return Task.CompletedTask;
    }

    private Task OnTagsChanged(IReadOnlyList<TagDto> tags)
    {
        _tags = tags.ToList();
        return Task.CompletedTask;
    }

    private async Task LoadSprintsAsync()
    {
        _sprintsOpen = [];
        _sprintId = string.Empty;
        if (_selectedProjectId == Guid.Empty)
        {
            return;
        }

        try
        {
            _sprintsOpen = await Sprints.GetOpenListAsync(_selectedProjectId);
        }
        catch (Exception)
        {
            _sprintsOpen = [];
        }
    }

    private async Task LoadAssigneeOptionsAsync()
    {
        _canAssign = false;
        _assignees = [];
        try
        {
            if (!await IsGrantedAsync(TicketingPermissions.Assign))
            {
                return;
            }

            _assignees = await TicketAppService.GetCreateAssigneeOptionsAsync() ?? [];
            _canAssign = true;
        }
        catch (Exception)
        {
            _canAssign = false;
            _assignees = [];
        }
    }

    private bool AcceptsText()
    {
        var missingSubject = string.IsNullOrWhiteSpace(_input.Subject);
        var missingDescription = string.IsNullOrWhiteSpace(_input.Description);
        if (!missingSubject && !missingDescription && !_intakePending)
        {
            return true;
        }

        if (missingSubject)
        {
            _fieldErrors = new SbSaveFieldErrorSet([("_subject", L[TicketingErrorCodes.TicketSubjectRequired].Value)]);
        }

        if (missingDescription)
        {
            _descriptionError = L[TicketingErrorCodes.TicketDescriptionRequired];
        }

        return false;
    }

    private Task CancelAsync()
    {
        if (OnClosed.HasDelegate)
        {
            return OnClosed.InvokeAsync();
        }

        NavigationManager.NavigateTo("/panel/works/work");
        return Task.CompletedTask;
    }
}
