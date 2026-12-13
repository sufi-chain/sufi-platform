using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Menus;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;

public partial class TicketBoardSprintHeader
{
    [Parameter] public TicketSprintBoardHeaderDto? Header { get; set; }

    [Parameter] public EventCallback<string> SelectionChanged { get; set; }

    [Parameter] public EventCallback Changed { get; set; }

    private ITicketSprintAppService Sprints => LazyGetRequiredService(ref _sprints);
    private ITicketSprintAppService? _sprints;

    private bool _completeOpen;
    private string _moveKey = string.Empty;

    private string Title => Header == null
        ? string.Empty
        : Header.Backlog
            ? L["Ticketing:Backlog"].Value
            : Header.Name;

    private string Dates
    {
        get
        {
            if (Header?.StartOn is not DateTime start || Header.EndOn is not DateTime end)
            {
                return string.Empty;
            }

            return $"{FormatDisplayTime(start, "yyyy-MM-dd")} – {FormatDisplayTime(end, "yyyy-MM-dd")}";
        }
    }

    private string BurndownHref =>
        $"{TicketingMenus.BacklogUrl}?projectId={Header?.ProjectId}&sprintId={Header?.SprintId}";

    private IEnumerable<TicketSprintBoardOptionDto> MoveTargets =>
        Header?.Options.Where(option =>
            option.State is TicketSprintState.Planned or TicketSprintState.Active &&
            option.Key != Header.SprintId?.ToString("D"))
        ?? [];

    private string OptionText(TicketSprintBoardOptionDto option) =>
        option.Key == TicketSprintBoardSelection.Backlog || string.IsNullOrWhiteSpace(option.Name)
            ? L["Ticketing:Backlog"].Value
            : option.Name;

    private async Task OnSelectionChanged(string? value)
    {
        if (Header == null || string.IsNullOrWhiteSpace(value) || value == Header.Selection)
        {
            return;
        }

        await SelectionChanged.InvokeAsync(value);
    }

    private Task StartAsync(Guid sprintId) => ExecuteWithLoadingAsync(async () =>
    {
        await Sprints.StartAsync(sprintId);
        await Changed.InvokeAsync();
    }, "sprint-start");

    private void OpenComplete()
    {
        _moveKey = string.Empty;
        _completeOpen = true;
    }

    private Task CloseComplete()
    {
        _completeOpen = false;
        return Task.CompletedTask;
    }

    private Task OnCompleteOpenChanged(bool open)
    {
        _completeOpen = open;
        return Task.CompletedTask;
    }

    private Task CompleteAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (Header?.SprintId is not Guid sprintId)
        {
            return;
        }

        await Sprints.CompleteAsync(sprintId, new CompleteTicketSprintInput
        {
            MoveUnfinishedToSprintId = Guid.TryParse(_moveKey, out var id) ? id : null
        });
        _completeOpen = false;
        await Changed.InvokeAsync();
    }, "sprint-complete");
}
