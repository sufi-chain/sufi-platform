using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Tickets;

public partial class TicketList : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadTickets = "load-tickets";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketAppService TicketAppService => LazyGetRequiredService(ref _ticketAppService);
    private ITicketAppService? _ticketAppService;
    private ITicketWorkflowAppService WorkflowAppService => LazyGetRequiredService(ref _workflowAppService);
    private ITicketWorkflowAppService? _workflowAppService;
    private List<TicketWorkflowStatusOptionDto> _statusOptions = [];
    private ITicketSavedFilterAppService SavedFilterAppService => LazyGetRequiredService(ref _savedFiltersService);
    private ITicketSavedFilterAppService? _savedFiltersService;
    private ITicketBulkEditAppService BulkEditAppService => LazyGetRequiredService(ref _bulkEdit);
    private ITicketBulkEditAppService? _bulkEdit;
    private List<TicketSavedFilterDto> _savedFilters = [];
    private string _savedFilterId = string.Empty;
    private string _filterName = string.Empty;
    private string _query = string.Empty;
    private bool _shareFilter;
    private List<TicketListDto> _selected = [];
    private string _bulkStatus = string.Empty;
    private string _bulkPriority = string.Empty;
    private Guid? _bulkAssigneeId;
    private string _bulkComment = string.Empty;
    private string _bulkAddLabels = string.Empty;
    private string _bulkRemoveLabels = string.Empty;
    private TicketSavedFilterDto? SelectedFilter => _savedFilters.FirstOrDefault(filter => filter.Id.ToString() == _savedFilterId);

    private SbDataGrid<TicketListDto>? _gridRef;
    private int _pageIndex;
    private int _pageSize = 20;
    private long _totalCount;
    private const string AssigneeMe = "me";
    private const string AssigneeUnassigned = "unassigned";
    private const string AssigneeSpecific = "agent";
    private const string SlaNone = "none";
    private const string ProjectNone = "none";

    private string? _keyword;
    private string _project = string.Empty;
    private Guid? SelectedProjectId => Guid.TryParse(_project, out var projectId) ? projectId : null;
    private bool _allowNoProject;
    private List<TicketProjectFilterOptionDto> _projectOptions = [];
    private string _status = string.Empty;
    private string? _gridStatus;
    private string? _gridPriority;
    private string _priority = string.Empty;
    private string _assignee = string.Empty;
    private string _sla = string.Empty;
    private Guid? _agentId;

    private bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(_keyword) ||
        !string.IsNullOrWhiteSpace(_project) ||
        !string.IsNullOrWhiteSpace(_status) ||
        !string.IsNullOrWhiteSpace(_priority) ||
        !string.IsNullOrWhiteSpace(_assignee) ||
        !string.IsNullOrWhiteSpace(_sla);

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingTickets"];
        }
        var options = await TicketAppService.GetProjectFilterOptionsAsync();
        _allowNoProject = options.AllowNoProject;
        _projectOptions = options.Projects ?? [];
        _statusOptions = await WorkflowAppService.GetStatusOptionsAsync();
        _savedFilters = await SavedFilterAppService.GetListAsync();
        if (HelpDeskProjectId is Guid projectId)
        {
            _project = projectId.ToString();
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await ExecuteWithLoadingAsync(
                () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
                LoadingKeys.LoadTickets);
        }
    }

    private async Task<SbDataResponse<TicketListDto>> LoadTicketsDataAsync(SbDataRequest request)
    {
        var noProjectOnly = _project == ProjectNone;
        Guid? projectId = null;
        if (!noProjectOnly && Guid.TryParse(_project, out var parsedProjectId))
        {
            projectId = parsedProjectId;
        }

        SyncPanelFromGrid(request);

        var result = await TicketAppService.GetListAsync(new GetTicketsInput
        {
            Sorting = request.Sorts.Count > 0
                ? string.Join(", ", request.Sorts.Select(s => s.Direction == SbSortDirection.Descending ? $"{s.Field} DESC" : s.Field))
                : "CreationTime",
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            MaxResultCount = request.PageSize,
            Keyword = request.GetFilterValue("Subject") ?? request.Search ?? _keyword,
            Number = request.GetFilterValue("Number"),
            WorkflowStatusIds = Guid.TryParse(_status, out var statusId) ? [statusId] : null,
            Priority = TryParseEnum<TicketPriority>(_priority),
            AssigneeId = _assignee == AssigneeMe ? CurrentUser.Id : _assignee == AssigneeSpecific ? _agentId : null,
            UnassignedOnly = _assignee == AssigneeUnassigned,
            ProjectId = projectId,
            NoProjectOnly = noProjectOnly,
            SlaStatus = _sla == SlaNone ? null : TryParseEnum<TicketSlaStatus>(_sla),
            WithoutSla = _sla == SlaNone,
            RequireSlaDue = _sla == nameof(TicketSlaStatus.OnTrack)
        });

        _totalCount = result.TotalCount;
        return new SbDataResponse<TicketListDto>(result.Items, result.TotalCount);
    }

    private Task CreateTicketAsync()
    {
        Guid? projectId = Guid.TryParse(_project, out var parsed) && parsed != Guid.Empty ? parsed : null;
        NavigationManager.NavigateTo(TicketCreateLink.Agent(projectId));
        return Task.CompletedTask;
    }

    private Task OpenTicketAsync(Guid id)
    {
        NavigationManager.NavigateTo($"/panel/works/tickets/{id}");
        return Task.CompletedTask;
    }

    private async Task RefreshAsync()
    {
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTickets);
    }

    private async Task ApplyFiltersAsync()
    {
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(async () =>
        {
            if (_gridRef == null)
            {
                return;
            }

            await SyncGridColumnAsync("Status", _status);
            await SyncGridColumnAsync("Priority", _priority);
            _gridStatus = string.IsNullOrWhiteSpace(_status) ? null : _status;
            _gridPriority = string.IsNullOrWhiteSpace(_priority) ? null : _priority;
            await _gridRef.RefreshDataAsync();
        }, LoadingKeys.LoadTickets);
    }

    private void SyncPanelFromGrid(SbDataRequest request)
    {
        var changed = false;
        var gridStatus = request.GetFilterValue("Status");
        if (gridStatus != null)
        {
            changed = _status != gridStatus;
            _status = gridStatus;
            _gridStatus = gridStatus;
        }
        else if (_gridStatus != null)
        {
            changed = true;
            _status = string.Empty;
            _gridStatus = null;
        }

        var gridPriority = request.GetFilterValue("Priority");
        if (gridPriority != null)
        {
            changed = changed || _priority != gridPriority;
            _priority = gridPriority;
            _gridPriority = gridPriority;
        }
        else if (_gridPriority != null)
        {
            changed = true;
            _priority = string.Empty;
            _gridPriority = null;
        }

        if (changed)
        {
            _ = InvokeAsync(StateHasChanged);
        }
    }

    private async Task SyncGridColumnAsync(string field, string value)
    {
        if (_gridRef == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            await _gridRef.RemoveFilterAsync(field);
            return;
        }

        await _gridRef.SetFilterAsync(field, SbFilterOperator.Equals, value);
    }

    private async Task ClearFiltersAsync()
    {
        _keyword = null;
        _project = string.Empty;
        _status = string.Empty;
        _priority = string.Empty;
        _assignee = string.Empty;
        _sla = string.Empty;
        _agentId = null;
        _gridStatus = null;
        _gridPriority = null;
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(async () =>
        {
            if (_gridRef == null)
            {
                return;
            }

            await _gridRef.ClearAllFiltersAsync();
        }, LoadingKeys.LoadTickets);
    }

    private Task OnAgentChangedAsync(Guid? agentId)
    {
        _agentId = agentId;
        return Task.CompletedTask;
    }

    private string SavedFilterLabel(TicketSavedFilterDto filter) =>
        filter.IsShared ? $"{filter.Name} · {L["Ticketing:SharedFilter"]}" : filter.Name;

    private Task OnSavedFilterChangedAsync(string? value)
    {
        _savedFilterId = value ?? string.Empty;
        var filter = SelectedFilter;
        if (filter == null)
        {
            return Task.CompletedTask;
        }

        _filterName = filter.Name;
        _query = filter.Query;
        _shareFilter = filter.IsShared;
        _status = filter.WorkflowStatusId?.ToString() ?? string.Empty;
        _priority = filter.Priority?.ToString() ?? string.Empty;
        _keyword = filter.Keyword;
        _project = filter.NoProjectOnly ? ProjectNone : filter.ProjectId?.ToString() ?? string.Empty;
        _assignee = filter.UnassignedOnly ? AssigneeUnassigned : filter.AssigneeId.HasValue ? AssigneeSpecific : string.Empty;
        _agentId = filter.AssigneeId;
        _sla = filter.WithoutSla ? SlaNone : filter.SlaStatus?.ToString() ?? string.Empty;
        return ApplyFiltersAsync();
    }

    private async Task SaveFilterAsync()
    {
        var input = BuildFilterInput();
        if (SelectedFilter?.IsOwner == true)
        {
            await SavedFilterAppService.UpdateAsync(SelectedFilter.Id, input);
        }
        else
        {
            var created = await SavedFilterAppService.CreateAsync(input);
            _savedFilterId = created.Id.ToString();
        }

        _savedFilters = await SavedFilterAppService.GetListAsync();
    }

    private async Task DeleteFilterAsync()
    {
        if (SelectedFilter == null)
        {
            return;
        }

        await SavedFilterAppService.DeleteAsync(SelectedFilter.Id);
        _savedFilterId = string.Empty;
        _savedFilters = await SavedFilterAppService.GetListAsync();
    }

    private SaveTicketSavedFilterInput BuildFilterInput()
    {
        Guid? projectId = Guid.TryParse(_project, out var parsedProject) ? parsedProject : null;
        return new SaveTicketSavedFilterInput
        {
            Name = _filterName,
            IsShared = _shareFilter,
            Query = _query,
            ProjectId = projectId,
            NoProjectOnly = _project == ProjectNone,
            WorkflowStatusId = Guid.TryParse(_status, out var statusId) ? statusId : null,
            Priority = TryParseEnum<TicketPriority>(_priority),
            AssigneeId = _assignee == AssigneeSpecific ? _agentId : null,
            UnassignedOnly = _assignee == AssigneeUnassigned,
            Keyword = _keyword,
            SlaStatus = _sla == SlaNone ? null : TryParseEnum<TicketSlaStatus>(_sla),
            WithoutSla = _sla == SlaNone
        };
    }

    private Task OnSelectedChanged(IReadOnlyList<TicketListDto> items)
    {
        _selected = items?.ToList() ?? [];
        return Task.CompletedTask;
    }

    private Task OnBulkAssigneeChangedAsync(Guid? userId)
    {
        _bulkAssigneeId = userId;
        return Task.CompletedTask;
    }

    private async Task ApplyBulkAsync()
    {
        var result = await BulkEditAppService.ApplyAsync(new BulkEditTicketsInput
        {
            TicketIds = _selected.Select(ticket => ticket.Id).ToList(),
            ToStatusId = Guid.TryParse(_bulkStatus, out var statusId) ? statusId : null,
            Priority = TryParseEnum<TicketPriority>(_bulkPriority),
            AssigneeId = _bulkAssigneeId,
            TransitionComment = _bulkComment,
            AddLabels = SplitLabels(_bulkAddLabels),
            RemoveLabels = SplitLabels(_bulkRemoveLabels)
        });
        await Message.InfoAsync(L["Ticketing:BulkResult", result.UpdatedCount, result.Failures.Count]);
        await ApplyFiltersAsync();
    }

    private static List<string> SplitLabels(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private async Task HandleFilterKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await ApplyFiltersAsync();
        }
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTickets);
    }

    private async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTickets);
    }

    private static TEnum? TryParseEnum<TEnum>(string? value) where TEnum : struct
    {
        return Enum.TryParse<TEnum>(value, out var parsed) ? parsed : null;
    }

    private IReadOnlyList<SbFilterOption> StatusFilterItems =>
        _statusOptions
            .Select(status => new SbFilterOption(status.Id.ToString(), LocalizeStoredName(status.Name)))
            .ToList();

    private IReadOnlyList<SbFilterOption> PriorityFilterItems =>
        Enum.GetValues<TicketPriority>()
            .Select(priority => new SbFilterOption(priority.ToString(), GetPriorityText(priority)))
            .ToList();

    private string ProjectLabel(TicketListDto item)
    {
        if (item.ProjectMissing ||
            (item.ProjectId is Guid projectId && projectId != Guid.Empty && string.IsNullOrWhiteSpace(item.ProjectName)))
        {
            return L["Ticketing:DeletedProject"];
        }

        if (item.ProjectId is null || item.ProjectId == Guid.Empty)
        {
            return L["Ticketing:NoProject"];
        }

        return item.ProjectName!;
    }


    private SbColor GetPriorityColor(TicketPriority priority) => priority switch
    {
        TicketPriority.Low => SbColor.Muted,
        TicketPriority.Normal => SbColor.Info,
        TicketPriority.High => SbColor.Warning,
        TicketPriority.Urgent => SbColor.Danger,
        TicketPriority.Critical => SbColor.Danger,
        _ => SbColor.Default
    };

    private string GetPriorityText(TicketPriority priority) => L[$"TicketPriority:{priority}"];

    private SbColor GetSlaColor(TicketSlaStatus status) => status switch
    {
        TicketSlaStatus.OnTrack => SbColor.Success,
        TicketSlaStatus.AtRisk => SbColor.Warning,
        TicketSlaStatus.Breached => SbColor.Danger,
        TicketSlaStatus.Paused => SbColor.Muted,
        _ => SbColor.Default
    };

    private string GetSlaText(TicketSlaStatus status) => L[$"TicketSlaStatus:{status}"];
}
