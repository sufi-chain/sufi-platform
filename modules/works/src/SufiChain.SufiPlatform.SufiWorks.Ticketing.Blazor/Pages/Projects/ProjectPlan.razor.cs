using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sprints;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Projects;

public partial class ProjectPlan
{
    [Parameter] public Guid ProjectId { get; set; }

    private ITicketSprintAppService Sprints => LazyGetRequiredService(ref _sprints);
    private ITicketSprintAppService? _sprints;
    private ITicketReleaseAppService Releases => LazyGetRequiredService(ref _releases);
    private ITicketReleaseAppService? _releases;

    private TicketSprintDto? _activeSprint;
    private List<EstimateRow> _estimates = [];
    private List<TicketEpicProgressDto> _epics = [];
    private List<TicketRoadmapEventDto> _events = [];
    private bool _sprintOpen;
    private bool _versionOpen;
    private string _sprintName = string.Empty;
    private string _sprintGoal = string.Empty;
    private DateOnly? _sprintStart;
    private DateOnly? _sprintEnd;
    private string _versionName = string.Empty;
    private DateOnly? _versionOn;

    private Guid _loadedProjectId;

    protected override async Task OnParametersSetAsync()
    {
        if (ProjectId == Guid.Empty || ProjectId == _loadedProjectId)
        {
            return;
        }

        _loadedProjectId = ProjectId;
        await LoadAsync();
    }

    private Task LoadAsync() => ExecuteWithLoadingAsync(LoadPlanAsync, "load-project-plan");

    private async Task LoadPlanAsync()
    {
        var board = await Sprints.GetBoardAsync(new GetSprintBoardInput
        {
            ProjectId = ProjectId,
            MaxResultCount = 100
        });
        _activeSprint = board.Sprints.FirstOrDefault(sprint => sprint.State == TicketSprintState.Active)
            ?? board.Sprints.FirstOrDefault(sprint => sprint.State == TicketSprintState.Planned);
        _estimates = board.Backlog.Items.Select(item => new EstimateRow(item)).ToList();
        _epics = await Sprints.GetEpicProgressAsync(ProjectId);
        var roadmap = await Releases.GetRoadmapAsync(ProjectId);
        _events = roadmap.Events;
    }

    private Task OpenSprintAsync()
    {
        _sprintName = string.Empty;
        _sprintGoal = string.Empty;
        _sprintStart = DateOnly.FromDateTime(DateTime.UtcNow);
        _sprintEnd = _sprintStart.Value.AddDays(14);
        _sprintOpen = true;
        return Task.CompletedTask;
    }

    private async Task CreateSprintAsync()
    {
        if (!_sprintStart.HasValue || !_sprintEnd.HasValue || string.IsNullOrWhiteSpace(_sprintName))
        {
            return;
        }

        await Sprints.CreateAsync(new SaveTicketSprintInput
        {
            ProjectId = ProjectId,
            Name = _sprintName,
            Goal = _sprintGoal,
            StartOn = _sprintStart.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            EndOn = _sprintEnd.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
        });
        _sprintOpen = false;
        await LoadAsync();
    }

    private async Task StartAsync(Guid id)
    {
        await Sprints.StartAsync(id);
        await LoadAsync();
    }

    private Task OpenVersionAsync()
    {
        _versionName = string.Empty;
        _versionOn = null;
        _versionOpen = true;
        return Task.CompletedTask;
    }

    private async Task CreateVersionAsync()
    {
        if (string.IsNullOrWhiteSpace(_versionName))
        {
            return;
        }

        await Releases.CreateVersionAsync(new SaveTicketVersionInput
        {
            ProjectId = ProjectId,
            Name = _versionName,
            ReleaseDate = _versionOn?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
        });
        _versionOpen = false;
        await LoadAsync();
    }

    private async Task SaveEstimatesAsync()
    {
        foreach (var row in _estimates.Where(row => row.Changed))
        {
            await Sprints.SetEstimateAsync(row.Id, new SetTicketEstimateInput
            {
                StoryPoints = row.ParsedPoints(),
                OriginalEstimateMinutes = row.ParsedMinutes()
            });
        }

        await LoadAsync();
    }

    private sealed class EstimateRow
    {
        public EstimateRow(TicketPlanningItemDto item)
        {
            Id = item.Id;
            Number = item.Number;
            Subject = item.Subject;
            Status = item.WorkflowStatusName;
            Points = item.StoryPoints?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            Hours = item.OriginalEstimateMinutes is int minutes
                ? (minutes / 60m).ToString("0.####", CultureInfo.InvariantCulture)
                : string.Empty;
            OriginalPoints = Points;
            OriginalHours = Hours;
        }

        public Guid Id { get; }

        public string Number { get; }

        public string Subject { get; }

        public string Status { get; }

        public string Points { get; set; }

        public string Hours { get; set; }

        public string OriginalPoints { get; }

        public string OriginalHours { get; }

        public bool Changed => Points != OriginalPoints || Hours != OriginalHours;

        public decimal? ParsedPoints() =>
            decimal.TryParse(Points, NumberStyles.Number, CultureInfo.InvariantCulture, out var points) ? points : null;

        public int? ParsedMinutes() =>
            decimal.TryParse(Hours, NumberStyles.Number, CultureInfo.InvariantCulture, out var hours)
                ? (int)Math.Round(hours * 60m)
                : null;
    }
}
