using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Menus;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class Backlog : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    private ITicketSprintAppService Sprints => LazyGetRequiredService(ref _sprints);
    private ITicketSprintAppService? _sprints;
    private ITicketAppService Tickets => LazyGetRequiredService(ref _tickets);
    private ITicketAppService? _tickets;

    private List<TicketProjectFilterOptionDto> _projects = [];
    private TicketSprintBoardDto _board = new();
    private string _projectKey = string.Empty;
    private string _targetKey = string.Empty;
    private string _moveKey = string.Empty;
    private Guid? _projectId;
    private Guid? _targetSprintId;
    private Guid? _burndownSprintId;
    private Guid? _completeSprintId;
    private Guid? _estimateTicketId;
    private bool _createOpen;
    private bool _completeOpen;
    private bool _estimateOpen;
    private string _name = string.Empty;
    private string _goal = string.Empty;
    private string _pointsText = string.Empty;
    private string _hoursText = string.Empty;
    private DateOnly? _startOn;
    private DateOnly? _endOn;
    private IReadOnlyList<double> _remaining = [];
    private IReadOnlyList<double> _ideal = [];
    private IReadOnlyList<string> _burndownLabels = [];
    private IReadOnlyList<double> _completed = [];
    private IReadOnlyList<double> _committed = [];
    private IReadOnlyList<string> _velocityLabels = [];

    private IEnumerable<TicketSprintDto> _openSprints =>
        _board.Sprints.Where(sprint => sprint.State != TicketSprintState.Completed);

    private IEnumerable<TicketSprintDto> _moveTargets =>
        _openSprints.Where(sprint => sprint.Id != _completeSprintId);

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(PageLayout, L["Menu:TicketingBacklog"]);
        var options = await Tickets.GetProjectFilterOptionsAsync();
        _projects = options.Projects;
        var projectId = HelpDeskProjectId ?? QueryGuid("projectId");
        if (projectId.HasValue && _projects.Any(project => project.Id == projectId.Value))
        {
            _projectKey = projectId.Value.ToString();
            _projectId = projectId;
        }
        else if (_projects.Count == 1)
        {
            _projectKey = _projects[0].Id.ToString();
            _projectId = _projects[0].Id;
        }

        _burndownSprintId = QueryGuid("sprintId");
        if (_projectId.HasValue)
        {
            await LoadAsync();
        }
    }

    private async Task OnProjectChangedAsync(string? value)
    {
        _projectKey = value ?? string.Empty;
        _projectId = Guid.TryParse(_projectKey, out var id) ? id : null;
        _burndownSprintId = null;
        await LoadAsync();
    }

    private void OnTargetChanged(string? value)
    {
        _targetKey = value ?? string.Empty;
        _targetSprintId = Guid.TryParse(_targetKey, out var id) ? id : null;
    }

    private async Task LoadAsync()
    {
        if (!_projectId.HasValue)
        {
            _board = new TicketSprintBoardDto();
            ClearCharts();
            UseStandaloneChrome(PageLayout, PageLayout.Title ?? string.Empty);
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _board = await Sprints.GetBoardAsync(new GetSprintBoardInput
            {
                ProjectId = _projectId.Value,
                BurndownSprintId = _burndownSprintId,
                MaxResultCount = 50
            });
            ApplyCharts();
            var focus = _board.Burndown?.Name;
            if (string.IsNullOrWhiteSpace(focus))
            {
                UseStandaloneChrome(PageLayout, PageLayout.Title ?? string.Empty);
            }
            else
            {
                UseStandaloneChrome(
                    PageLayout,
                    PageLayout.Title ?? L["Menu:TicketingBacklog"],
                    new BreadcrumbItem(L["Menu:TicketingBacklog"], TicketingMenus.BacklogUrl),
                    new BreadcrumbItem(focus));
            }
        }, LoadingKeys.Load);
    }

    private async Task RefreshAsync() => await LoadAsync();

    private Task OpenCreateAsync()
    {
        _name = string.Empty;
        _goal = string.Empty;
        _startOn = DateOnly.FromDateTime(DateTime.UtcNow);
        _endOn = _startOn.Value.AddDays(14);
        _createOpen = true;
        return Task.CompletedTask;
    }

    private Task CloseCreateAsync()
    {
        _createOpen = false;
        return Task.CompletedTask;
    }

    private Task OnCreateOpenChangedAsync(bool open)
    {
        _createOpen = open;
        return Task.CompletedTask;
    }

    private async Task CreateAsync()
    {
        if (!_projectId.HasValue || !_startOn.HasValue || !_endOn.HasValue)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await Sprints.CreateAsync(new SaveTicketSprintInput
            {
                ProjectId = _projectId.Value,
                Name = _name,
                Goal = _goal,
                StartOn = _startOn.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                EndOn = _endOn.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
            });
            _createOpen = false;
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private async Task StartAsync(Guid id)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await Sprints.StartAsync(id);
            _burndownSprintId = id;
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private async Task DeleteAsync(Guid id)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await Sprints.DeleteAsync(id);
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private void OpenComplete(TicketSprintDto sprint)
    {
        _completeSprintId = sprint.Id;
        _moveKey = string.Empty;
        _completeOpen = true;
    }

    private Task CloseCompleteAsync()
    {
        _completeOpen = false;
        return Task.CompletedTask;
    }

    private Task OnCompleteOpenChangedAsync(bool open)
    {
        _completeOpen = open;
        return Task.CompletedTask;
    }

    private async Task CompleteAsync()
    {
        if (!_completeSprintId.HasValue)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await Sprints.CompleteAsync(_completeSprintId.Value, new CompleteTicketSprintInput
            {
                MoveUnfinishedToSprintId = Guid.TryParse(_moveKey, out var id) ? id : null
            });
            _completeOpen = false;
            _burndownSprintId = _completeSprintId;
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private async Task ShowBurndownAsync(Guid id)
    {
        _burndownSprintId = id;
        await LoadAsync();
    }

    private async Task AddAsync(Guid ticketId)
    {
        if (!_targetSprintId.HasValue)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await Sprints.AddTicketsAsync(_targetSprintId.Value, new SprintTicketIdsInput { TicketIds = [ticketId] });
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private void OpenEstimate(TicketPlanningItemDto item)
    {
        _estimateTicketId = item.Id;
        _pointsText = FormatPoints(item.StoryPoints);
        _hoursText = FormatHours(item.OriginalEstimateMinutes);
        _estimateOpen = true;
    }

    private Task CloseEstimateAsync()
    {
        _estimateOpen = false;
        return Task.CompletedTask;
    }

    private Task OnEstimateOpenChangedAsync(bool open)
    {
        _estimateOpen = open;
        return Task.CompletedTask;
    }

    private async Task SaveEstimateAsync()
    {
        if (!_estimateTicketId.HasValue)
        {
            return;
        }

        decimal? points = null;
        if (!string.IsNullOrWhiteSpace(_pointsText))
        {
            if (!decimal.TryParse(_pointsText, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
            {
                return;
            }

            points = parsed;
        }

        int? minutes = null;
        if (!string.IsNullOrWhiteSpace(_hoursText))
        {
            if (!decimal.TryParse(_hoursText, NumberStyles.Number, CultureInfo.InvariantCulture, out var hours))
            {
                return;
            }

            minutes = (int)decimal.Round(hours * 60m, 0, MidpointRounding.AwayFromZero);
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await Sprints.SetEstimateAsync(_estimateTicketId.Value, new SetTicketEstimateInput
            {
                StoryPoints = points,
                OriginalEstimateMinutes = minutes
            });
            _estimateOpen = false;
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private void OpenEpics()
    {
        var url = TicketingMenus.EpicsUrl;
        if (_projectId.HasValue)
        {
            url += "?projectId=" + _projectId.Value.ToString("D");
        }

        Navigation.NavigateTo(url);
    }

    private void ApplyCharts()
    {
        var burn = _board.Burndown?.Points ?? [];
        _remaining = burn.Select(point => (double)point.Remaining).ToList();
        _ideal = burn.Select(point => (double)point.Ideal).ToList();
        _burndownLabels = burn.Select(point => point.Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).ToList();
        _completed = _board.Velocity.Select(bar => (double)bar.CompletedPoints).ToList();
        _committed = _board.Velocity.Select(bar => (double)bar.CommittedPoints).ToList();
        _velocityLabels = _board.Velocity.Select(bar => bar.Name).ToList();
    }

    private void ClearCharts()
    {
        _remaining = [];
        _ideal = [];
        _burndownLabels = [];
        _completed = [];
        _committed = [];
        _velocityLabels = [];
    }

    private static string FormatPoints(decimal? points) =>
        points?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string FormatHours(int? minutes) =>
        minutes == null ? string.Empty : (minutes.Value / 60m).ToString("0.##", CultureInfo.InvariantCulture);

    private Guid? QueryGuid(string name)
    {
        var uri = Navigation.ToAbsoluteUri(Navigation.Uri);
        if (!QueryHelpers.ParseQuery(uri.Query).TryGetValue(name, out var values))
        {
            return null;
        }

        return Guid.TryParse(values.ToString(), out var id) ? id : null;
    }
}
