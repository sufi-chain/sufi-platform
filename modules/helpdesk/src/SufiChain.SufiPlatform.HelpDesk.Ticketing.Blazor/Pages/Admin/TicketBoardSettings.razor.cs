using Microsoft.AspNetCore.Components;
using Volo.Abp.Authorization;
using Microsoft.AspNetCore.WebUtilities;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class TicketBoardSettings
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketBoardAppService Boards => LazyGetRequiredService(ref _boardService);
    private ITicketBoardAppService? _boardService;
    private ITicketWorkflowAppService Workflows => LazyGetRequiredService(ref _workflowService);
    private ITicketWorkflowAppService? _workflowService;
    private IHelpDeskProjectAppService Projects => LazyGetRequiredService(ref _projectService);
    private IHelpDeskProjectAppService? _projectService;

    private bool _canListProjects;
    private List<HelpDeskProjectListDto> _projects = [];
    private List<TicketBoardDto> _boards = [];
    private List<TicketWorkflowStatusDto> _statuses = [];
    private readonly List<ColumnRow> _rows = [];
    private Guid _projectId;
    private Guid _boardId;
    private string _name = string.Empty;
    private string _query = string.Empty;
    private string _kind = nameof(TicketBoardKind.Kanban);
    private bool _isDefault;
    private bool _editing;
    private string _copyProjectId = string.Empty;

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
            _ = ExecuteWithLoadingAsync(() => LoadBoardsAsync(preferredBoardId: null), "boards");
        }
    }

    private string BoardId
    {
        get => _boardId == Guid.Empty ? string.Empty : _boardId.ToString();
        set
        {
            if (!Guid.TryParse(value, out var boardId) || boardId == _boardId)
            {
                return;
            }

            var board = _boards.FirstOrDefault(item => item.Id == boardId);
            if (board == null)
            {
                return;
            }

            Apply(board);
        }
    }

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(PageLayout, L["Menu:TicketingBoardSettings"]);
        await ExecuteWithLoadingAsync(LoadPageAsync, "boards");
    }

    private async Task LoadPageAsync()
    {
        _canListProjects = await IsGrantedAsync(HelpDeskPermissions.Projects.Default);
        if (_canListProjects)
        {
            try
            {
                var page = await Projects.GetListAsync(new GetHelpDeskProjectsInput { MaxResultCount = 100, IsActive = true });
                _projects = page.Items.ToList();
            }
            catch (AbpAuthorizationException)
            {
                _canListProjects = false;
                _projects = [];
            }
        }

        _copyProjectId = _projects.FirstOrDefault()?.Id.ToString() ?? string.Empty;
        _projectId = HelpDeskProjectId ?? QueryGuid("projectId") ?? _projects.FirstOrDefault()?.Id ?? Guid.Empty;
        if (_projectId == Guid.Empty)
        {
            return;
        }

        await LoadBoardsAsync(QueryGuid("boardId"));
    }

    private async Task LoadBoardsAsync(Guid? preferredBoardId)
    {
        _boards = await Boards.GetListAsync(_projectId);
        await LoadStatusesAsync();
        var board = _boards.FirstOrDefault(item => item.Id == preferredBoardId)
            ?? _boards.FirstOrDefault(item => item.IsDefault)
            ?? _boards.FirstOrDefault();
        if (board == null)
        {
            StartNew();
            return;
        }

        Apply(board);
    }

    private async Task LoadStatusesAsync()
    {
        try
        {
            var workflows = await Workflows.GetListAsync();
            var projectWorkflows = workflows.Where(workflow => workflow.ProjectId == _projectId).ToList();
            var source = projectWorkflows.Count > 0
                ? projectWorkflows
                : workflows.Where(workflow => workflow.ProjectId == null).ToList();
            _statuses = source.SelectMany(workflow => workflow.Statuses).OrderBy(status => status.SortOrder).ToList();
        }
        catch (AbpAuthorizationException)
        {
            _statuses = [];
        }
    }

    private void Apply(TicketBoardDto board)
    {
        _editing = true;
        _boardId = board.Id;
        _name = board.Name;
        _query = board.Query ?? string.Empty;
        _kind = board.Kind.ToString();
        _isDefault = board.IsDefault;
        _rows.Clear();
        foreach (var column in board.Columns.OrderBy(item => item.SortOrder))
        {
            _rows.Add(new ColumnRow
            {
                Id = column.Id,
                Name = column.Name ?? string.Empty,
                StatusId = column.WorkflowStatusId.ToString(),
                Wip = column.WipLimit?.ToString() ?? string.Empty,
                WipMode = column.WipMode.ToString()
            });
        }
    }

    private void StartNew()
    {
        _editing = true;
        _boardId = Guid.Empty;
        _name = L["Ticketing:BoardAdd"];
        _query = string.Empty;
        _kind = nameof(TicketBoardKind.Kanban);
        _isDefault = _boards.Count == 0;
        _rows.Clear();
    }

    private Task CreateAsync()
    {
        StartNew();
        return Task.CompletedTask;
    }

    private void AddColumn()
    {
        _rows.Add(new ColumnRow
        {
            StatusId = _statuses.FirstOrDefault()?.Id.ToString() ?? string.Empty
        });
    }

    private async Task SaveAsync()
    {
        if (_projectId == Guid.Empty || string.IsNullOrWhiteSpace(_name))
        {
            return;
        }

        var input = new SaveTicketBoardInput
        {
            ProjectId = _projectId,
            Name = _name.Trim(),
            Query = string.IsNullOrWhiteSpace(_query) ? null : _query.Trim(),
            IsDefault = _isDefault,
            Kind = Enum.TryParse<TicketBoardKind>(_kind, out var kind) ? kind : TicketBoardKind.Kanban,
            Columns = _rows
                .Where(row => Guid.TryParse(row.StatusId, out _))
                .Select((row, index) => new SaveTicketBoardColumnInput
                {
                    Id = row.Id,
                    WorkflowStatusId = Guid.Parse(row.StatusId),
                    Name = string.IsNullOrWhiteSpace(row.Name) ? null : row.Name,
                    SortOrder = index,
                    WipLimit = int.TryParse(row.Wip, out var wip) ? wip : null,
                    WipMode = Enum.TryParse<TicketBoardWipMode>(row.WipMode, out var mode) ? mode : TicketBoardWipMode.Warn
                })
                .ToList()
        };
        await ExecuteWithLoadingAsync(async () =>
        {
            var saved = _boardId == Guid.Empty
                ? await Boards.CreateAsync(input)
                : await Boards.UpdateAsync(_boardId, input);
            await LoadBoardsAsync(saved.Id);
            await Message.SuccessAsync(L["Ticketing:BoardSaved"]);
        }, "boards-save");
    }

    private async Task DeleteAsync()
    {
        if (_boardId == Guid.Empty)
        {
            return;
        }

        if (!await Message.ConfirmAsync(L["Ticketing:BoardDelete"]))
        {
            return;
        }

        var id = _boardId;
        await ExecuteWithLoadingAsync(async () =>
        {
            await Boards.DeleteAsync(id);
            await LoadBoardsAsync(preferredBoardId: null);
        }, "boards-delete");
    }

    private async Task CopyAsync()
    {
        if (!_canListProjects || _boardId == Guid.Empty || !Guid.TryParse(_copyProjectId, out var targetProjectId))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await Boards.CopyToProjectAsync(_boardId, new CopyTicketBoardInput { TargetProjectId = targetProjectId });
            await Message.SuccessAsync(L["Ticketing:BoardSaved"]);
        }, "boards-copy");
    }

    private Task OpenBoardAsync()
    {
        var board = _boardId == Guid.Empty ? string.Empty : $"&boardId={_boardId}";
        NavigationManager.NavigateTo($"/panel/helpdesk/work?view=board&projectId={_projectId}{board}");
        return Task.CompletedTask;
    }

    private Guid? QueryGuid(string name)
    {
        var uri = NavigationManager.ToAbsoluteUri(NavigationManager.Uri);
        if (!QueryHelpers.ParseQuery(uri.Query).TryGetValue(name, out var values))
        {
            return null;
        }

        return Guid.TryParse(values.ToString(), out var id) ? id : null;
    }

    private sealed class ColumnRow
    {
        public Guid? Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string StatusId { get; set; } = string.Empty;

        public string Wip { get; set; } = string.Empty;

        public string WipMode { get; set; } = nameof(TicketBoardWipMode.Warn);
    }
}
