using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Versions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Planning;

public partial class TicketPlanningPanel
{
    [Parameter] public Guid TicketId { get; set; }

    [Parameter] public Guid? ProjectId { get; set; }

    private ITicketWorkLogAppService WorkLogs => LazyGetRequiredService(ref _workLogs);
    private ITicketWorkLogAppService? _workLogs;
    private ITicketReleaseAppService Releases => LazyGetRequiredService(ref _releases);
    private ITicketReleaseAppService? _releases;

    private TicketTimeSummaryDto _summary = new();
    private TicketPlanningLinksDto _links = new();
    private List<TicketVersionDto> _versions = [];
    private List<TicketComponentDto> _components = [];
    private string _workDate = string.Empty;
    private string _minutes = string.Empty;
    private string _note = string.Empty;
    private string _remaining = string.Empty;
    private string _selectedVersion = string.Empty;
    private string _selectedComponent = string.Empty;
    private Guid _loadedTicket;

    protected override async Task OnParametersSetAsync()
    {
        if (TicketId == Guid.Empty || TicketId == _loadedTicket)
        {
            return;
        }

        _loadedTicket = TicketId;
        _workDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
        await ExecuteWithLoadingAsync(ReloadAsync, "planning");
    }

    private async Task ReloadAsync()
    {
        _summary = await WorkLogs.GetTicketTimeAsync(TicketId);
        _remaining = _summary.RemainingEstimateMinutes?.ToString() ?? string.Empty;
        if (ProjectId is { } projectId && projectId != Guid.Empty)
        {
            _versions = await Releases.GetVersionsAsync(projectId);
            _components = await Releases.GetComponentsAsync(projectId);
            _links = await Releases.GetTicketLinksAsync(TicketId);
        }
    }

    private async Task LogAsync()
    {
        if (!int.TryParse(_minutes, out var minutes) || !DateTime.TryParse(_workDate, out var workDate))
        {
            return;
        }

        var setRemaining = int.TryParse(_remaining, out var remaining);
        await WorkLogs.CreateAsync(TicketId, new CreateTicketWorkLogInput
        {
            WorkDate = DateTime.SpecifyKind(workDate, DateTimeKind.Utc),
            Minutes = minutes,
            Note = _note,
            SetRemainingEstimate = setRemaining,
            RemainingEstimateMinutes = setRemaining ? remaining : null
        });
        _minutes = string.Empty;
        _note = string.Empty;
        await ReloadAsync();
    }

    private async Task SaveLinksAsync()
    {
        var versionIds = _links.FixVersionIds.ToList();
        var componentIds = _links.ComponentIds.ToList();
        if (Guid.TryParse(_selectedVersion, out var versionId) && !versionIds.Contains(versionId))
        {
            versionIds.Add(versionId);
        }

        if (Guid.TryParse(_selectedComponent, out var componentId) && !componentIds.Contains(componentId))
        {
            componentIds.Add(componentId);
        }

        _links = await Releases.SetTicketLinksAsync(TicketId, new SetTicketPlanningLinksInput
        {
            FixVersionIds = versionIds,
            ComponentIds = componentIds
        });
        _selectedVersion = string.Empty;
        _selectedComponent = string.Empty;
    }
}
