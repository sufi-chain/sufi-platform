using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Composer;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Portal;

public partial class MyTicketCreate : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Create = "create";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketPortalAppService TicketPortalAppService => LazyGetRequiredService(ref _ticketPortalAppService);
    private ITicketPortalAppService? _ticketPortalAppService;
    private ITicketIntakeAppService IntakeAppService => LazyGetRequiredService(ref _intakeAppService);
    private ITicketIntakeAppService? _intakeAppService;

    private CreateMyTicketInput _input = new();
    private string? _subject;
    private string? _description;
    private SbTextField<string>? _subjectField;
    private SbTextArea? _descriptionField;
    private TicketCommentComposer? _attachments;
    [SupplyParameterFromQuery(Name = "projectId")]
    public Guid? ProjectId { get; set; }

    private Guid _selectedProjectId;
    private bool _intakePending;
    private readonly TicketIntakeProjectPicker _picker = new();
    private SbSaveFieldErrorSet _fieldErrors = SbSaveFieldErrorSet.Empty;
    private string? _descriptionError;

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Ticketing:CreateTicket"];
        _picker.Apply(await IntakeAppService.GetProjectsAsync(), ProjectId);
        CopyProject(clearDraft: false);
    }

    private Task OnProjectChanged(string? value)
    {
        _picker.Change(value);
        CopyProject(clearDraft: true);
        return Task.CompletedTask;
    }

    private void CopyProject(bool clearDraft)
    {
        _selectedProjectId = _picker.SelectedProjectId;
        _input.ProjectId = _selectedProjectId == Guid.Empty ? null : _selectedProjectId;
        if (clearDraft)
        {
            _input.IntakeDraftId = null;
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

        await ExecuteWithLoadingAsync(async () =>
        {
            if (_attachments != null)
            {
                _input.Attachments = _attachments.CopyQueuedUploads();
            }

            var ticket = await TicketPortalAppService.CreateAsync(_input);

            await Message.SuccessAsync(
                L["Ticketing:Saved"].Value,
                options: options => options.Blocking = true);
            NavigationManager.NavigateTo($"/panel/portal/helpdesk/my-tickets/{ticket.Id}");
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
        NavigationManager.NavigateTo("/panel/portal/helpdesk/my-tickets");
        return Task.CompletedTask;
    }
}
