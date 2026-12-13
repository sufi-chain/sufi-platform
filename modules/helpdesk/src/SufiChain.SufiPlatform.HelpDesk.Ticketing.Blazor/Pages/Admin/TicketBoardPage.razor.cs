using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.WebUtilities;
using SufiChain.SufiBlazor.Components.Builder;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class TicketBoardPage
{
    private const int PageSize = 20;

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketBoardAppService Boards => LazyGetRequiredService(ref _boardService);
    private ITicketBoardAppService? _boardService;
    private ITicketBoardCardLayoutAppService Layouts => LazyGetRequiredService(ref _layouts);
    private ITicketBoardCardLayoutAppService? _layouts;
    private ITicketBoardLaneAppService LaneQuery => LazyGetRequiredService(ref _laneQuery);
    private ITicketBoardLaneAppService? _laneQuery;
    private ITicketAppService Tickets => LazyGetRequiredService(ref _ticketService);
    private ITicketAppService? _ticketService;
    private ITicketWorkflowAppService Workflows => LazyGetRequiredService(ref _workflowService);
    private ITicketWorkflowAppService? _workflowService;
    private IHelpDeskProjectAppService Projects => LazyGetRequiredService(ref _projectService);
    private IHelpDeskProjectAppService? _projectService;
    private ITicketSprintBoardAppService SprintBoards => LazyGetRequiredService(ref _sprintBoards);
    private ITicketSprintBoardAppService? _sprintBoards;
    private ITicketBoardMoveAppService BoardMoves => LazyGetRequiredService(ref _boardMoves);
    private ITicketBoardMoveAppService? _boardMoves;

    private bool _canListProjects;
    private bool _projectAccessChecked;
    private bool _canManage;
    private List<HelpDeskProjectListDto> _projectsList = [];
    private List<TicketBoardDto> _boardsList = [];
    private TicketBoardDto? _board;
    private TicketBoardCardLayoutDto? _layout;
    private readonly Dictionary<Guid, TicketBoardCardModelDto> _cards = [];
    private readonly List<BoardColumnView> _columns = [];
    private readonly Dictionary<Guid, string> _statusNames = [];
    private List<TicketWorkflowStatusOptionDto> _statusOptions = [];
    private readonly TicketBoardQuickFilter _quickFilter = new();
    private Guid _hydratedBoardId;
    private List<TicketBoardIssueTypeOptionDto> _issueTypes = [];
    private List<TicketBoardNamedOptionDto> _labels = [];
    private List<TicketBoardNamedOptionDto> _epics = [];
    private readonly Dictionary<Guid, TicketIssueTypeLevel> _levels = [];
    private readonly Dictionary<Guid, string> _typeNames = [];
    private readonly Dictionary<Guid, string> _titles = [];
    private readonly Dictionary<Guid, TicketSwimlaneCard> _relatives = [];
    private string? _queryError;
    private bool _savedQueryApplied;
    private Guid _projectId;
    private string _swimlane = TicketBoardSwimlaneKeys.None;
    private string _keyword = string.Empty;
    private const string NewColumnStatus = "new";
    private bool _addColumnOpen;
    private string _newColumnName = string.Empty;
    private string _newColumnStatusId = NewColumnStatus;
    private string _priorityKey = string.Empty;
    private string _labelKey = string.Empty;
    private string? _sprintSelection;
    private TicketSprintBoardHeaderDto? _sprintHeader;
    private readonly SbDragSession _dragSession = new();

    private IReadOnlyList<HelpDeskProjectListDto> _projects => _projectsList;
    private IReadOnlyList<TicketBoardDto> _boards => _boardsList;

    private string ProjectId
    {
        get => _projectId == Guid.Empty ? string.Empty : _projectId.ToString();
        set
        {
            if (!Guid.TryParse(value, out var projectId) || projectId == _projectId)
            {
                return;
            }

            _projectId = projectId;
            _ = ChangeProjectAsync();
        }
    }

    private string BoardId
    {
        get => _board?.Id.ToString() ?? string.Empty;
        set
        {
            if (!Guid.TryParse(value, out var boardId) || _board?.Id == boardId)
            {
                return;
            }

            var board = _boardsList.FirstOrDefault(item => item.Id == boardId);
            if (board == null)
            {
                return;
            }

            _board = board;
            _sprintSelection = null;
            _ = ReloadTicketsAsync();
        }
    }

    private string Swimlane
    {
        get => _swimlane;
        set
        {
            if (!TicketBoardSwimlaneKeys.IsKnown(value) || value == _swimlane)
            {
                return;
            }

            _swimlane = value;
            if (value == TicketBoardSwimlaneKeys.Epic)
            {
                _ = EnsureRelativesAsync();
            }
        }
    }

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(PageLayout, L["Menu:TicketingBoard"]);
        await ExecuteWithLoadingAsync(LoadPageAsync, "board");
    }

    private async Task LoadPageAsync()
    {
        _canListProjects = await IsGrantedAsync(HelpDeskPermissions.Projects.Default);
        _projectAccessChecked = true;
        _canManage = await IsGrantedAsync(TicketingPermissions.ManageBoards);
        if (_canListProjects)
        {
            var page = await Projects.GetListAsync(new GetHelpDeskProjectsInput { MaxResultCount = 100, IsActive = true });
            _projectsList = page.Items.ToList();
        }

        _projectId = HelpDeskProjectId ?? QueryGuid("projectId") ?? _projectsList.FirstOrDefault()?.Id ?? Guid.Empty;
        _sprintSelection = QueryValue("sprint");
        if (_projectId == Guid.Empty)
        {
            return;
        }

        await LoadBoardsAsync(QueryGuid("boardId"));
        await LoadTicketsAsync();
    }

    private async Task ChangeProjectAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _sprintSelection = null;
            _quickFilter.Clear();
            await LoadBoardsAsync(preferredBoardId: null);
            await LoadTicketsAsync();
        }, "board");
    }

    private Task ReloadTicketsAsync() => ExecuteWithLoadingAsync(LoadTicketsAsync, "board");

    private Task SaveQuickFilterAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (_board == null)
        {
            return;
        }

        var query = TicketBoardQuickFilterJql.Merge(_board.Query, _quickFilter, Vocabulary(), DateTime.UtcNow);
        var saved = await Boards.SaveQueryAsync(_board.Id, new SaveTicketBoardQueryInput { Query = query });
        _board.Query = saved.Query;
        _hydratedBoardId = _board.Id;
        await LoadTicketsAsync();
    }, "board-save");

    private void HydrateChips()
    {
        if (_board == null || _hydratedBoardId == _board.Id)
        {
            return;
        }

        _hydratedBoardId = _board.Id;
        _quickFilter.CopyFrom(TicketBoardQuickFilterJql.Read(_board.Query, Vocabulary(), DateTime.UtcNow));
    }

    private TicketBoardQuickFilterVocabulary Vocabulary() => new()
    {
        Labels = _labels.GroupBy(item => item.Id).ToDictionary(group => group.Key, group => group.First().Name),
        IssueTypes = _issueTypes.GroupBy(item => item.Id).ToDictionary(group => group.Key, group => group.First().Name),
        Statuses = _statusOptions.GroupBy(item => item.Id).ToDictionary(group => group.Key, group => group.First().Name)
    };

    private string ColumnColor(Guid statusId) =>
        _statusOptions.FirstOrDefault(item => item.Id == statusId)?.Color ?? "#64748b";

    private async Task OnPriorityChangedAsync(string? value)
    {
        _priorityKey = value ?? string.Empty;
        _quickFilter.Priority = Enum.TryParse<TicketPriority>(_priorityKey, out var priority) ? priority : null;
        await ReloadTicketsAsync();
    }

    private async Task OnLabelChangedAsync(string? value)
    {
        _labelKey = value ?? string.Empty;
        _quickFilter.LabelId = Guid.TryParse(_labelKey, out var labelId) ? labelId : null;
        await ReloadTicketsAsync();
    }

    private async Task LoadBoardsAsync(Guid? preferredBoardId)
    {
        _boardsList = await Boards.GetListAsync(_projectId);
        if (_boardsList.Count == 0)
        {
            await EnsureDefaultBoardAsync();
        }

        _board = _boardsList.FirstOrDefault(board => board.Id == preferredBoardId)
            ?? _boardsList.FirstOrDefault(board => board.IsDefault)
            ?? _boardsList.FirstOrDefault();
        if (_board is { Columns.Count: 0 })
        {
            await FillEmptyBoardAsync();
        }
        var options = await Workflows.GetStatusOptionsAsync();
        _statusOptions = options;
        _statusNames.Clear();
        foreach (var option in options)
        {
            _statusNames[option.Id] = LocalizeStoredName(option.Name);
        }

        await LoadFilterOptionsAsync();
    }

    private async Task EnsureDefaultBoardAsync()
    {
        if (!_canManage || _projectId == Guid.Empty)
        {
            return;
        }

        try
        {
            var workflows = await Workflows.GetListAsync();
            var workflow = workflows.FirstOrDefault(item => item.ProjectId == _projectId && item.IsDefault)
                ?? workflows.FirstOrDefault(item => item.ProjectId == _projectId);
            var chosen = ChooseBoardStatuses(workflow?.Statuses);
            if (chosen.Count == 0)
            {
                return;
            }

            var created = await Boards.CreateAsync(new SaveTicketBoardInput
            {
                ProjectId = _projectId,
                Name = "Default board",
                IsDefault = true,
                Kind = TicketBoardKind.Kanban,
                Columns = chosen.Select((status, index) => new SaveTicketBoardColumnInput
                {
                    WorkflowStatusId = status.Id,
                    SortOrder = index
                }).ToList()
            });
            _boardsList = [created];
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Help Desk could not create a default board for {ProjectId}.", _projectId);
        }
    }

    private async Task FillEmptyBoardAsync()
    {
        if (_board == null || !_canManage)
        {
            return;
        }

        try
        {
            var workflows = await Workflows.GetListAsync();
            var workflow = workflows.FirstOrDefault(item => item.ProjectId == _projectId && item.IsDefault)
                ?? workflows.FirstOrDefault(item => item.ProjectId == _projectId);
            var chosen = ChooseBoardStatuses(workflow?.Statuses);
            if (chosen.Count == 0)
            {
                return;
            }

            var updated = await Boards.UpdateAsync(_board.Id, new SaveTicketBoardInput
            {
                ProjectId = _projectId,
                Name = _board.Name,
                Query = _board.Query,
                IsDefault = _board.IsDefault,
                Kind = _board.Kind,
                Columns = chosen.Select((status, index) => new SaveTicketBoardColumnInput
                {
                    WorkflowStatusId = status.Id,
                    SortOrder = index
                }).ToList()
            });
            var index = _boardsList.FindIndex(board => board.Id == updated.Id);
            if (index >= 0)
            {
                _boardsList[index] = updated;
            }

            _board = updated;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Help Desk could not add columns to {BoardId}.", _board.Id);
        }
    }

    private static List<TicketWorkflowStatusDto> ChooseBoardStatuses(IReadOnlyList<TicketWorkflowStatusDto>? statuses)
    {
        if (statuses == null || statuses.Count == 0)
        {
            return [];
        }

        var picked = new List<TicketWorkflowStatusDto>();
        void Add(TicketWorkflowStatusDto? status)
        {
            if (status != null && picked.All(item => item.Id != status.Id))
            {
                picked.Add(status);
            }
        }

        Add(statuses.FirstOrDefault(status => status.IsInitial) ?? statuses.FirstOrDefault(status => status.Key is "New" or "ToDo"));
        Add(statuses.FirstOrDefault(status => status.Key == "InProgress"));
        Add(statuses.FirstOrDefault(status => status.Key is "Resolved" or "Done")
            ?? statuses.FirstOrDefault(status => status.IsFinal && !status.IsCancelled));
        return picked.Count > 0
            ? picked
            : statuses.OrderBy(status => status.SortOrder).Take(3).ToList();
    }

    private async Task LoadFilterOptionsAsync()
    {
        var options = await LaneQuery.GetQuickFilterOptionsAsync(_projectId);
        _issueTypes = options.IssueTypes;
        _labels = options.Labels;
        _epics = options.Epics;
        _levels.Clear();
        _typeNames.Clear();
        foreach (var type in _issueTypes)
        {
            _levels[type.Id] = type.Level;
            _typeNames[type.Id] = type.Name;
        }
    }

    private async Task LoadTicketsAsync()
    {
        _columns.Clear();
        _cards.Clear();
        _layout = null;
        _queryError = null;
        _savedQueryApplied = false;
        _relatives.Clear();
        _titles.Clear();
        if (_board == null)
        {
            _hydratedBoardId = Guid.Empty;
            _sprintHeader = null;
            return;
        }

        HydrateChips();
        await LoadSprintHeaderAsync();

        foreach (var column in _board.Columns.OrderBy(item => item.SortOrder))
        {
            if (!_quickFilter.IncludesColumn(column.WorkflowStatusId))
            {
                continue;
            }

            _columns.Add(new BoardColumnView
            {
                StatusId = column.WorkflowStatusId,
                Name = !string.IsNullOrWhiteSpace(column.Name)
                    ? column.Name
                    : _statusNames.TryGetValue(column.WorkflowStatusId, out var name) ? name : column.WorkflowStatusId.ToString(),
                WipLimit = column.WipLimit
            });
        }

        if (_columns.Count == 0)
        {
            var check = await LaneQuery.CheckSavedQueryAsync(_board.Query);
            _queryError = check.QueryErrorMessage;
            _savedQueryApplied = check.SavedQueryApplied;
            return;
        }

        foreach (var column in _columns.ToList())
        {
            if (!await AppendColumnAsync(column))
            {
                _columns.Clear();
                _cards.Clear();
                return;
            }
        }

        if (_swimlane == TicketBoardSwimlaneKeys.Epic)
        {
            await LoadRelativesAsync();
        }

        await LoadCardsAsync();
    }

    private async Task LoadMoreAsync(BoardColumnView column)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            if (!await AppendColumnAsync(column))
            {
                return;
            }

            if (_swimlane == TicketBoardSwimlaneKeys.Epic)
            {
                await LoadRelativesAsync();
            }

            await LoadCardsAsync();
        }, "board-more");
    }

    private async Task<bool> AppendColumnAsync(BoardColumnView column)
    {
        var page = await LaneQuery.GetColumnAsync(new GetTicketBoardColumnInput
        {
            ProjectId = _projectId,
            WorkflowStatusId = column.StatusId,
            Keyword = string.IsNullOrWhiteSpace(_keyword) ? null : _keyword.Trim(),
            SavedQuery = _board?.Query,
            SkipCount = column.Tickets.Count,
            MaxResultCount = PageSize,
            Filter = _quickFilter,
            SprintId = SprintFilter ? _sprintHeader!.SprintId : null,
            BacklogOnly = SprintFilter && _sprintHeader!.Backlog
        });
        if (!string.IsNullOrWhiteSpace(page.QueryErrorCode))
        {
            _queryError = string.IsNullOrWhiteSpace(page.QueryErrorMessage) ? page.QueryErrorCode : page.QueryErrorMessage;
            _savedQueryApplied = false;
            return false;
        }

        _savedQueryApplied = page.SavedQueryApplied;
        column.TotalCount = page.TotalCount;
        foreach (var item in page.Items)
        {
            RememberTitle(item.Id, item.Number, item.Subject);
        }

        TicketBoardLivePaging.AppendPage(column, page.Items);
        return true;
    }

    private Task EnsureRelativesAsync() => ExecuteWithLoadingAsync(LoadRelativesAsync, "board-lanes");

    private async Task LoadRelativesAsync()
    {
        var ids = _columns.SelectMany(column => column.Tickets).Select(ticket => ticket.Id).Distinct().ToList();
        var ancestors = await LaneQuery.GetAncestorsAsync(_projectId, ids);
        _relatives.Clear();
        foreach (var source in ancestors)
        {
            _relatives[source.TicketId] = new TicketSwimlaneCard
            {
                TicketId = source.TicketId,
                IssueTypeId = source.IssueTypeId,
                Level = source.Level,
                ParentTicketId = source.ParentTicketId,
                AssigneeId = source.AssigneeId,
                Priority = source.Priority
            };
            if (!string.IsNullOrWhiteSpace(source.Title))
            {
                _titles[source.TicketId] = source.Title;
            }
        }
    }

    private async Task LoadCardsAsync()
    {
        if (_board == null)
        {
            return;
        }

        var boardId = _board.Id;
        _layout = await Layouts.GetOrCreateAsync(new GetOrCreateTicketBoardCardLayoutInput
        {
            BoardId = boardId,
            ProjectId = _board.ProjectId,
            DisplayName = _board.Name
        });
        var ticketIds = _columns.SelectMany(column => column.Tickets).Select(ticket => ticket.Id).Distinct().ToList();
        var cards = await Layouts.GetCardsAsync(new GetTicketBoardCardsInput
        {
            BoardId = boardId,
            ProjectId = _board.ProjectId,
            TicketIds = ticketIds
        });
        _layout = cards.Layout.BoardId == boardId ? cards.Layout : _layout;
        _cards.Clear();
        var tickets = _columns.SelectMany(column => column.Tickets).ToDictionary(ticket => ticket.Id);
        foreach (var card in cards.Cards)
        {
            if (tickets.TryGetValue(card.TicketId, out var ticket))
            {
                card.AssigneeName ??= ticket.AssignedAgentName;
                card.TypeName ??= ticket.IssueTypeName;
            }

            _cards[card.TicketId] = card;
        }
    }

    private IReadOnlyList<TicketSwimlaneBucket> Lanes()
    {
        var cards = _columns.SelectMany(column => column.Tickets).Select(ticket => new TicketSwimlaneCard
        {
            TicketId = ticket.Id,
            IssueTypeId = ticket.IssueTypeId,
            Level = ticket.IssueTypeId is Guid typeId && _levels.TryGetValue(typeId, out var level) ? level : null,
            ParentTicketId = ticket.ParentTicketId,
            AssigneeId = ticket.AssignedAgentId,
            Priority = ticket.Priority
        }).ToList();
        return TicketBoardSwimlaneGrouper.Group(
            _swimlane,
            cards,
            _swimlane == TicketBoardSwimlaneKeys.Epic ? _relatives : null);
    }

    private static IEnumerable<TicketListDto> ColumnTickets(BoardColumnView column, TicketSwimlaneBucket lane)
    {
        var ids = lane.TicketIds.ToHashSet();
        return column.Tickets.Where(ticket => ids.Contains(ticket.Id));
    }

    private string LaneTitle(TicketSwimlaneBucket lane)
    {
        if (lane.Key == TicketBoardSwimlaneKeys.Unassigned)
        {
            return L["Ticketing:CardLayoutUnassigned"];
        }

        if (lane.Key == TicketBoardSwimlaneKeys.NoEpic)
        {
            return L["Ticketing:Swimlane:NoEpic"];
        }

        if (lane.Key == TicketBoardSwimlaneKeys.NoIssueType)
        {
            return L["Ticketing:Swimlane:NoIssueType"];
        }

        if (_swimlane == TicketBoardSwimlaneKeys.Priority && Enum.TryParse<TicketPriority>(lane.Key, out var priority))
        {
            return L[$"TicketPriority:{priority}"];
        }

        if (_swimlane == TicketBoardSwimlaneKeys.IssueType
            && lane.EntityId is Guid typeId
            && _typeNames.TryGetValue(typeId, out var typeName))
        {
            return typeName;
        }

        if (_swimlane == TicketBoardSwimlaneKeys.Epic
            && lane.EntityId is Guid epicId
            && _titles.TryGetValue(epicId, out var title))
        {
            return title;
        }

        var name = _columns
            .SelectMany(column => column.Tickets)
            .FirstOrDefault(item => item.AssignedAgentId?.ToString("D") == lane.Key)
            ?.AssignedAgentName;
        return string.IsNullOrWhiteSpace(name) ? lane.Key : name;
    }

    private void RememberTitle(Guid ticketId, string? number, string? subject)
    {
        if (string.IsNullOrWhiteSpace(subject))
        {
            _titles[ticketId] = number ?? string.Empty;
            return;
        }

        _titles[ticketId] = string.IsNullOrWhiteSpace(number) ? subject : $"{number} {subject}";
    }

    private IEnumerable<TicketWorkflowStatusOptionDto> ColumnChoices()
    {
        var used = _columns.Select(column => column.StatusId).ToHashSet();
        var workflowId = _statusOptions.FirstOrDefault(status => used.Contains(status.Id))?.WorkflowId;
        return _statusOptions.Where(status =>
            !used.Contains(status.Id) && (workflowId == null || status.WorkflowId == workflowId));
    }

    private void OpenAddColumn()
    {
        _newColumnName = string.Empty;
        _newColumnStatusId = ColumnChoices().FirstOrDefault()?.Id.ToString() ?? NewColumnStatus;
        _addColumnOpen = true;
    }

    private void CloseAddColumn() => _addColumnOpen = false;

    private async Task SaveColumnAsync()
    {
        if (_board == null || string.IsNullOrWhiteSpace(_newColumnName))
        {
            return;
        }

        var statusId = await ResolveNewColumnStatusAsync();
        if (statusId == Guid.Empty)
        {
            return;
        }

        var columns = _board.Columns
            .OrderBy(column => column.SortOrder)
            .Select(column => new SaveTicketBoardColumnInput
            {
                Id = column.Id,
                WorkflowStatusId = column.WorkflowStatusId,
                Name = column.Name,
                SortOrder = column.SortOrder,
                WipLimit = column.WipLimit,
                WipMode = column.WipMode
            })
            .ToList();
        columns.Add(new SaveTicketBoardColumnInput
        {
            WorkflowStatusId = statusId,
            Name = _newColumnName.Trim(),
            SortOrder = columns.Count
        });
        var boardId = _board.Id;
        await ExecuteWithLoadingAsync(async () =>
        {
            await Boards.UpdateAsync(boardId, new SaveTicketBoardInput
            {
                ProjectId = _board.ProjectId,
                Name = _board.Name,
                Query = _board.Query,
                IsDefault = _board.IsDefault,
                Kind = _board.Kind,
                Columns = columns
            });
            _addColumnOpen = false;
            await LoadBoardsAsync(boardId);
            await LoadTicketsAsync();
        }, "board-column");
    }

    private async Task<Guid> ResolveNewColumnStatusAsync()
    {
        if (Guid.TryParse(_newColumnStatusId, out var existing))
        {
            return existing;
        }

        var used = _columns.Select(column => column.StatusId).ToHashSet();
        var workflowId = _statusOptions.FirstOrDefault(status => used.Contains(status.Id))?.WorkflowId
            ?? _statusOptions.FirstOrDefault()?.WorkflowId;
        if (workflowId == null)
        {
            return Guid.Empty;
        }

        var name = _newColumnName.Trim();
        var workflow = await Workflows.AddStatusAsync(workflowId.Value, new SaveTicketWorkflowStatusInput
        {
            Name = name,
            NameFa = name,
            NameEn = name,
            NameAr = name,
            NameEs = name,
            SortOrder = _statusOptions.Count + 1,
            Category = TicketWorkflowStatusCategory.InProgress,
            ShowOnPortal = true,
            Color = "#64748b"
        });
        return workflow.Statuses
            .OrderByDescending(status => status.SortOrder)
            .Select(status => status.Id)
            .FirstOrDefault();
    }

    private Guid? _panelTicketId;

    private Guid? _pendingMoveId;

    private string PanelTitle
    {
        get
        {
            if (_panelTicketId is not Guid ticketId)
            {
                return string.Empty;
            }

            return _columns
                .SelectMany(column => column.Tickets)
                .FirstOrDefault(ticket => ticket.Id == ticketId)
                ?.Number ?? string.Empty;
        }
    }

    private void OpenTicketPanel(Guid ticketId)
    {
        _panelTicketId = ticketId;
    }

    private Task OnTicketPanelChanged(bool open)
    {
        if (!open)
        {
            _panelTicketId = null;
        }

        return Task.CompletedTask;
    }

    private async Task OnPointerDropAsync(BoardPointerDrop drop)
    {
        if (_board == null)
        {
            return;
        }

        TicketListDto? ticket = null;
        Guid source = Guid.Empty;
        foreach (var column in _columns)
        {
            var found = column.Tickets.FirstOrDefault(item => item.Id == drop.TicketId);
            if (found == null)
            {
                continue;
            }

            ticket = found;
            source = column.StatusId;
            break;
        }

        if (ticket == null || _columns.All(column => column.StatusId != drop.StatusId))
        {
            return;
        }

        if (source == drop.StatusId)
        {
            var ids = _columns.First(column => column.StatusId == source).Tickets.Select(item => item.Id).ToList();
            var index = ids.IndexOf(drop.TicketId);
            Guid? currentBefore = index >= 0 && index < ids.Count - 1 ? ids[index + 1] : null;
            if (currentBefore == drop.BeforeTicketId)
            {
                return;
            }
        }

        PlaceTicketForMove(ticket, source, drop);
        _pendingMoveId = drop.TicketId;

        try
        {
            await ExecuteWithLoadingAsync(async () =>
            {
                var result = await BoardMoves.MoveAsync(new MoveTicketOnBoardInput
                {
                    BoardId = _board.Id,
                    TicketId = drop.TicketId,
                    ToWorkflowStatusId = drop.StatusId,
                    Place = drop.BeforeTicketId.HasValue ? TicketBoardRankPlace.Before : TicketBoardRankPlace.End,
                    BeforeTicketId = drop.BeforeTicketId
                });
                if (result.WipWarning)
                {
                    await Message.WarnAsync(L["Ticketing:BoardWipOver"]);
                }

                await LoadTicketsAsync();
            }, "board-move");
        }
        catch (Exception exception)
        {
            await LoadTicketsAsync();
            await HandleErrorAsync(exception);
        }
        finally
        {
            _pendingMoveId = null;
        }
    }

    private void PlaceTicketForMove(TicketListDto ticket, Guid sourceStatusId, BoardPointerDrop drop)
    {
        var source = _columns.First(column => column.StatusId == sourceStatusId);
        var target = _columns.First(column => column.StatusId == drop.StatusId);
        source.Tickets.Remove(ticket);
        if (source != target)
        {
            source.TotalCount = Math.Max(0, source.TotalCount - 1);
            target.TotalCount++;
            ticket.WorkflowStatusId = drop.StatusId;
        }

        var beforeIndex = drop.BeforeTicketId is Guid beforeId
            ? target.Tickets.FindIndex(item => item.Id == beforeId)
            : -1;
        if (beforeIndex < 0)
        {
            target.Tickets.Add(ticket);
        }
        else
        {
            target.Tickets.Insert(beforeIndex, ticket);
        }
    }

    private Task OpenSettingsAsync()
    {
        NavigationManager.NavigateTo($"/panel/admin/helpdesk/projects/{_projectId}?tab=settings");
        return Task.CompletedTask;
    }

    private bool SprintFilter => _board?.Kind == TicketBoardKind.Scrum && _sprintHeader is { Applies: true };

    private async Task LoadSprintHeaderAsync()
    {
        if (_board == null || _board.Kind != TicketBoardKind.Scrum)
        {
            _sprintHeader = null;
            return;
        }

        _sprintHeader = await SprintBoards.GetHeaderAsync(new GetTicketSprintBoardHeaderInput
        {
            BoardId = _board.Id,
            Selection = _sprintSelection
        });
        _sprintSelection = string.IsNullOrWhiteSpace(_sprintHeader.Selection) ? null : _sprintHeader.Selection;
    }

    private Task OnSprintSelectionChanged(string selection)
    {
        _sprintSelection = selection;
        return ReloadTicketsAsync();
    }

    private Guid? QueryGuid(string name)
    {
        var value = QueryValue(name);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    private string? QueryValue(string name)
    {
        var uri = NavigationManager.ToAbsoluteUri(NavigationManager.Uri);
        if (!QueryHelpers.ParseQuery(uri.Query).TryGetValue(name, out var values))
        {
            return null;
        }

        var text = values.ToString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private sealed class BoardColumnView : ITicketBoardLiveColumn
    {
        public Guid StatusId { get; init; }

        public string Name { get; init; } = string.Empty;

        public int? WipLimit { get; init; }

        public long TotalCount { get; set; }

        public int ServerSkip { get; set; }

        public List<TicketListDto> Tickets { get; } = [];
    }
}
