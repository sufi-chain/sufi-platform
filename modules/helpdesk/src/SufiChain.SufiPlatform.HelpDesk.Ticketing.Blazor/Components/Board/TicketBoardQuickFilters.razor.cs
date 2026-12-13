using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;

public partial class TicketBoardQuickFilters
{
    private const string AssigneeMe = "me";
    private const string AssigneeUnassigned = "unassigned";
    private const string AssigneeSpecific = "specific";

    [Parameter] public TicketBoardQuickFilter Filter { get; set; } = new();

    [Parameter] public EventCallback OnChanged { get; set; }

    [Parameter] public bool CanSave { get; set; }

    [Parameter] public EventCallback OnSave { get; set; }

    [Parameter] public IReadOnlyList<TicketBoardIssueTypeOptionDto> IssueTypes { get; set; } = [];

    [Parameter] public IReadOnlyList<TicketBoardNamedOptionDto> Epics { get; set; } = [];

    [Parameter] public IReadOnlyList<TicketBoardNamedOptionDto> Labels { get; set; } = [];

    [Parameter] public IReadOnlyList<TicketWorkflowStatusOptionDto> Statuses { get; set; } = [];

    private readonly List<StatusChoice> _statuses = [];
    private string _assigneeMode = string.Empty;
    private string _label = string.Empty;
    private string _issueType = string.Empty;
    private string _epic = string.Empty;
    private string _priority = string.Empty;
    private Guid? _agentId;

    protected override void OnParametersSet()
    {
        if (!AssigneeModeAgrees())
        {
            if (Filter.UnassignedOnly)
            {
                _assigneeMode = AssigneeUnassigned;
                _agentId = null;
            }
            else if (Filter.AssigneeId == Guid.Empty)
            {
                _assigneeMode = AssigneeSpecific;
                _agentId = null;
            }
            else if (Filter.AssigneeId is Guid agentId)
            {
                _assigneeMode = AssigneeSpecific;
                _agentId = agentId;
            }
            else
            {
                _assigneeMode = string.Empty;
                _agentId = null;
            }
        }

        _label = Filter.LabelId?.ToString() ?? string.Empty;
        _issueType = Filter.IssueTypeId?.ToString() ?? string.Empty;
        _epic = Filter.EpicId?.ToString() ?? string.Empty;
        _priority = Filter.Priority?.ToString() ?? string.Empty;
        SyncStatuses();
    }

    private bool AssigneeModeAgrees() => _assigneeMode switch
    {
        AssigneeUnassigned => Filter.UnassignedOnly,
        AssigneeMe => !Filter.UnassignedOnly && Filter.AssigneeId == CurrentUser.Id,
        AssigneeSpecific => !Filter.UnassignedOnly && Filter.AssigneeId != null,
        _ => !Filter.UnassignedOnly && Filter.AssigneeId is null
    };

    private void SyncStatuses()
    {
        var incoming = Statuses ?? [];
        if (_statuses.Count == incoming.Count && _statuses.Select(status => status.Id).SequenceEqual(incoming.Select(status => status.Id)))
        {
            var selected = Filter.StatusIds.ToHashSet();
            foreach (var status in _statuses)
            {
                status.Selected = selected.Contains(status.Id);
            }

            return;
        }

        var chosen = Filter.StatusIds.ToHashSet();
        _statuses.Clear();
        _statuses.AddRange(incoming.Select(status => new StatusChoice
        {
            Id = status.Id,
            Name = LocalizeStoredName(status.Name),
            Selected = chosen.Contains(status.Id)
        }));
    }

    private Task OnAssigneeModeAsync(string? value)
    {
        _assigneeMode = value ?? string.Empty;
        Filter.UnassignedOnly = _assigneeMode == AssigneeUnassigned;
        if (_assigneeMode == AssigneeMe)
        {
            Filter.AssigneeId = CurrentUser.Id is Guid user && user != Guid.Empty ? user : Guid.Empty;
            Filter.UnassignedOnly = false;
        }
        else if (_assigneeMode == AssigneeSpecific)
        {
            Filter.AssigneeId = _agentId ?? Guid.Empty;
            Filter.UnassignedOnly = false;
        }
        else if (_assigneeMode != AssigneeUnassigned)
        {
            Filter.AssigneeId = null;
        }
        else
        {
            Filter.AssigneeId = null;
        }

        return NotifyAsync();
    }

    private Task OnAgentChangedAsync(Guid? agentId)
    {
        _agentId = agentId;
        Filter.AssigneeId = agentId ?? Guid.Empty;
        Filter.UnassignedOnly = false;
        return NotifyAsync();
    }

    private Task OnLabelAsync(string? value)
    {
        _label = value ?? string.Empty;
        Filter.LabelId = Guid.TryParse(_label, out var id) ? id : null;
        return NotifyAsync();
    }

    private Task OnIssueTypeAsync(string? value)
    {
        _issueType = value ?? string.Empty;
        Filter.IssueTypeId = Guid.TryParse(_issueType, out var id) ? id : null;
        return NotifyAsync();
    }

    private Task OnEpicAsync(string? value)
    {
        _epic = value ?? string.Empty;
        Filter.EpicId = Guid.TryParse(_epic, out var id) ? id : null;
        return NotifyAsync();
    }

    private Task OnPriorityAsync(string? value)
    {
        _priority = value ?? string.Empty;
        Filter.Priority = Enum.TryParse<TicketPriority>(_priority, out var priority) ? priority : null;
        return NotifyAsync();
    }

    private Task OnStatusChangedAsync()
    {
        Filter.StatusIds = _statuses.Where(status => status.Selected).Select(status => status.Id).ToList();
        return NotifyAsync();
    }

    private Task ClearAsync()
    {
        Filter.Clear();
        _assigneeMode = string.Empty;
        _agentId = null;
        _label = string.Empty;
        _issueType = string.Empty;
        _epic = string.Empty;
        _priority = string.Empty;
        foreach (var status in _statuses)
        {
            status.Selected = false;
        }

        return NotifyAsync();
    }

    private Task NotifyAsync() => OnChanged.InvokeAsync();

    private sealed class StatusChoice
    {
        public Guid Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public bool Selected { get; set; }
    }
}
