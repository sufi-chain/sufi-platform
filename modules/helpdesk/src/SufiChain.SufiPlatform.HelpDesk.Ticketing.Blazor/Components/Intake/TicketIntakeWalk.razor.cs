using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Intake;

public partial class TicketIntakeWalk
{
    [Parameter] public Guid ProjectId { get; set; }

    [Parameter] public EventCallback<bool> PendingChanged { get; set; }

    [Parameter] public EventCallback<Guid?> DraftIdChanged { get; set; }

    private ITicketIntakeAppService IntakeAppService => LazyGetRequiredService(ref _intakeAppService);
    private ITicketIntakeAppService? _intakeAppService;

    private Guid _loadedProjectId;
    private bool _started;
    private bool _pending;
    private TicketIntakeProgressDto? _progress;
    private string _text = string.Empty;
    private string? _error;

    protected override async Task OnParametersSetAsync()
    {
        if (_started && _loadedProjectId == ProjectId)
        {
            return;
        }

        _started = true;
        _loadedProjectId = ProjectId;
        await StartAsync();
    }

    private async Task StartAsync()
    {
        _progress = null;
        _error = null;
        _text = string.Empty;
        if (ProjectId == Guid.Empty)
        {
            await PublishAsync(pending: false, draftId: null);
            return;
        }

        try
        {
            var progress = await IntakeAppService.StartAsync(new StartTicketIntakeInput
            {
                ProjectId = ProjectId
            });
            await ApplyAsync(progress);
        }
        catch (BusinessException exception)
        {
            _error = MessageText(exception);
            _progress = null;
            await PublishAsync(pending: false, draftId: null);
        }
    }

    private Task ChooseAsync(string value) => AnswerAsync(value, custom: false);

    private Task SubmitTextAsync() => AnswerAsync(null, custom: true);

    private async Task AnswerAsync(string? selected, bool custom)
    {
        if (_progress?.DraftId is not Guid draftId || string.IsNullOrWhiteSpace(_progress.StepKey))
        {
            return;
        }

        var text = custom ? _text : null;
        if (string.IsNullOrWhiteSpace(selected) && string.IsNullOrWhiteSpace(text))
        {
            _error = L["Ticketing:IntakeRequired"];
            return;
        }

        try
        {
            var progress = await IntakeAppService.AnswerAsync(new AnswerTicketIntakeInput
            {
                DraftId = draftId,
                StepKey = _progress.StepKey,
                FieldKey = _progress.FieldKey,
                SelectedValue = selected,
                Text = text,
                IsCustomAnswer = custom && _progress.Options.Count > 0
            });
            _text = string.Empty;
            await ApplyAsync(progress);
        }
        catch (BusinessException exception)
        {
            _error = MessageText(exception);
        }
    }

    private async Task ApplyAsync(TicketIntakeProgressDto progress)
    {
        _error = null;
        var pending = progress.IsActive && !progress.IsComplete;
        _progress = pending ? progress : null;
        var draftId = progress.IsActive && progress.IsComplete ? progress.DraftId : null;
        await PublishAsync(pending, draftId);
    }

    private async Task PublishAsync(bool pending, Guid? draftId)
    {
        _pending = pending;
        await PendingChanged.InvokeAsync(pending);
        await DraftIdChanged.InvokeAsync(draftId);
    }

    private string MessageText(BusinessException exception)
    {
        return string.IsNullOrWhiteSpace(exception.Code) ? exception.Message : L[exception.Code];
    }
}
