using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Builder;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;

public partial class TicketBoardColumnBody
{
    [Parameter] public IReadOnlyList<TicketListDto> Tickets { get; set; } = [];

    [Parameter] public IReadOnlyDictionary<Guid, TicketBoardCardModelDto> Cards { get; set; } = new Dictionary<Guid, TicketBoardCardModelDto>();

    [Parameter] public TicketBoardCardLayoutDto? Layout { get; set; }

    [Parameter] public Guid StatusId { get; set; }

    [Parameter] public Guid BoardId { get; set; }

    [Parameter] public IReadOnlyList<TicketBoardColumnOption> Columns { get; set; } = [];

    [Parameter] public bool HasMore { get; set; }

    [Parameter] public EventCallback OnLoadMore { get; set; }

    [Parameter] public EventCallback OnMoved { get; set; }

    [Parameter] public EventCallback<Guid> OnOpen { get; set; }

    [Parameter] public Guid? PendingTicketId { get; set; }

    private ITicketBoardMoveAppService Moves => LazyGetRequiredService(ref _moves);
    private ITicketBoardMoveAppService? _moves;
    private ITicketAppService TicketApi => LazyGetRequiredService(ref _ticketApi);
    private ITicketAppService? _ticketApi;

    private bool _open;
    private bool _blocked;
    private bool _fromDrop;
    private Guid _ticketId;
    private Guid _sourceStatus;
    private Guid _screenFor;
    private string _columnId = string.Empty;
    private string _place = nameof(TicketBoardRankPlace.End);
    private string _comment = string.Empty;
    private TicketBoardRankPlace _pendingPlace = TicketBoardRankPlace.End;
    private Guid? _pendingBefore;
    private List<TicketTransitionOptionDto> _transitions = [];
    private TicketTransitionScreenDto? _screen;
    private readonly List<ScreenFieldRow> _fields = [];

    private Task NudgeAsync(Guid ticketId, int index, int direction)
    {
        var target = TicketBoardDrop.Nudge(Tickets.Select(ticket => ticket.Id).ToList(), index, direction);
        return MoveAsync(ticketId, StatusId, StatusId, target.Place, target.BeforeTicketId, comment: null, fields: null, fromDrop: true);
    }

    private async Task OpenMoveAsync(TicketListDto ticket)
    {
        _ticketId = ticket.Id;
        _sourceStatus = ticket.WorkflowStatusId;
        _columnId = StatusId.ToString();
        _place = nameof(TicketBoardRankPlace.End);
        _fromDrop = false;
        _pendingPlace = TicketBoardRankPlace.End;
        _pendingBefore = null;
        _screenFor = Guid.Empty;
        _comment = string.Empty;
        _fields.Clear();
        _screen = null;
        _blocked = false;
        _transitions = await TicketApi.GetAvailableTransitionsAsync(ticket.Id) ?? [];
        _open = true;
    }

    private IEnumerable<TicketBoardColumnOption> AllowedColumns()
    {
        var allowed = _transitions.Select(item => item.ToStatusId).ToHashSet();
        allowed.Add(_sourceStatus == Guid.Empty ? StatusId : _sourceStatus);
        return Columns.Where(column => allowed.Contains(column.StatusId));
    }

    private Task OnColumnChangedAsync(string? value)
    {
        var next = value ?? string.Empty;
        if (!string.Equals(next, _columnId, StringComparison.Ordinal))
        {
            _fromDrop = false;
            _screenFor = Guid.Empty;
        }

        _columnId = next;
        return Task.CompletedTask;
    }

    private async Task ApplyDialogAsync()
    {
        if (!Guid.TryParse(_columnId, out var statusId))
        {
            return;
        }

        if (statusId != _sourceStatus)
        {
            var ready = _screenFor == statusId;
            await PrepareScreenAsync(_ticketId, statusId);
            _screenFor = statusId;
            if (_blocked)
            {
                await Message.ErrorAsync(L["Ticketing:BoardMoveNotAllowed"]);
                return;
            }

            if (!ready && (_screen?.RequireComment == true || _fields.Count > 0))
            {
                return;
            }
        }

        var place = _fromDrop
            ? _pendingPlace
            : _place == nameof(TicketBoardRankPlace.Start)
                ? TicketBoardRankPlace.Start
                : TicketBoardRankPlace.End;
        var before = _fromDrop ? _pendingBefore : null;
        var fields = _fields.ToDictionary(field => field.Name, field => (string?)field.Text);
        await MoveAsync(_ticketId, _sourceStatus, statusId, place, before, _comment, fields, fromDrop: false);
    }

    private async Task MoveAsync(
        Guid ticketId,
        Guid sourceStatus,
        Guid statusId,
        TicketBoardRankPlace place,
        Guid? beforeTicketId,
        string? comment,
        Dictionary<string, string?>? fields,
        bool fromDrop)
    {
        if (BoardId == Guid.Empty)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            if (fromDrop && statusId != sourceStatus)
            {
                _sourceStatus = sourceStatus;
                await PrepareScreenAsync(ticketId, statusId);
                if (_blocked)
                {
                    await Message.ErrorAsync(L["Ticketing:BoardMoveNotAllowed"]);
                    return;
                }

                if (_screen?.RequireComment == true || _fields.Count > 0)
                {
                    _ticketId = ticketId;
                    _columnId = statusId.ToString();
                    _fromDrop = true;
                    _pendingPlace = place;
                    _pendingBefore = beforeTicketId;
                    _screenFor = statusId;
                    _open = true;
                    return;
                }
            }

            if (_blocked && statusId != sourceStatus)
            {
                await Message.ErrorAsync(L["Ticketing:BoardMoveNotAllowed"]);
                return;
            }

            var result = await Moves.MoveAsync(new MoveTicketOnBoardInput
            {
                BoardId = BoardId,
                TicketId = ticketId,
                ToWorkflowStatusId = statusId,
                Place = place,
                BeforeTicketId = beforeTicketId,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment,
                Fields = fields
            });
            _open = false;
            if (result.WipWarning)
            {
                await Message.WarnAsync(L["Ticketing:BoardWipOver"]);
            }

            await OnMoved.InvokeAsync();
        }, "board-move");
    }

    private async Task PrepareScreenAsync(Guid ticketId, Guid statusId)
    {
        _blocked = false;
        _screen = null;
        _fields.Clear();
        _comment = string.Empty;
        var transitions = _transitions;
        if (transitions.Count == 0 || _ticketId != ticketId)
        {
            transitions = await TicketApi.GetAvailableTransitionsAsync(ticketId) ?? [];
            _transitions = transitions;
        }

        var option = transitions.FirstOrDefault(item => item.ToStatusId == statusId);
        if (option == null)
        {
            return;
        }

        if (!option.RequiresScreen)
        {
            return;
        }

        _screen = await TicketApi.GetTransitionScreenAsync(ticketId, statusId);
        _fields.AddRange((_screen.Fields ?? []).Select(field => new ScreenFieldRow
        {
            Name = field.Name,
            Label = string.IsNullOrWhiteSpace(field.DisplayName) ? field.Name : field.DisplayName
        }));
    }

    private Task CloseAsync()
    {
        _open = false;
        return Task.CompletedTask;
    }

    private Task OnDialogChangedAsync(bool open)
    {
        _open = open;
        return Task.CompletedTask;
    }

    private sealed class ScreenFieldRow
    {
        public string Name { get; set; } = string.Empty;

        public string Label { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;
    }
}

public sealed record TicketBoardColumnOption(Guid StatusId, string Name);
