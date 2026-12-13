using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.AgentWorkspace;

public partial class AgentWorkspace : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadMine = "load-mine";
        public const string Presence = "presence";
        public const string Claim = "claim";
    }

    private const int HeartbeatIntervalSeconds = 60;

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketAppService TicketAppService => LazyGetRequiredService(ref _ticketAppService);
    private ITicketAppService? _ticketAppService;

    private IAgentPresenceAppService PresenceAppService => LazyGetRequiredService(ref _presenceAppService);
    private IAgentPresenceAppService? _presenceAppService;

    private IAgentCapacityAppService CapacityAppService => LazyGetRequiredService(ref _capacityAppService);
    private IAgentCapacityAppService? _capacityAppService;

    private int _openTickets;
    private int _maxOpenTickets;

    private string _presenceStatus = nameof(AgentPresenceStatus.Offline);
    private List<TicketListDto> _mine = [];
    private List<TicketListDto> _team = [];

    private PeriodicTimer? _heartbeatTimer;
    private CancellationTokenSource? _timerCts;
    private int _disposeOnce;

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(PageLayout, L["Menu:TicketingAgentWorkspace"]);

        await LoadPresenceAsync();
        await LoadCapacityAsync();
        await LoadQueuesAsync();

        _timerCts = new CancellationTokenSource();
        _heartbeatTimer = new PeriodicTimer(TimeSpan.FromSeconds(HeartbeatIntervalSeconds));
        _ = RunHeartbeatLoopAsync(_timerCts.Token);
    }

    private async Task LoadQueuesAsync()
    {
        var mine = await TicketAppService.GetListAsync(new GetTicketsInput
        {
            Sorting = "CreationTime DESC",
            MaxResultCount = 30,
            AssigneeId = CurrentUser.Id
        });
        _mine = mine.Items.ToList();

        var team = await TicketAppService.GetTeamQueueAsync(new GetTeamQueueInput
        {
            Sorting = "CreationTime DESC",
            MaxResultCount = 30,
            UnassignedOnly = true
        });
        _team = team.Items.ToList();
    }

    private async Task LoadCapacityAsync()
    {
        try
        {
            var load = await CapacityAppService.GetMineAsync();
            _openTickets = load.OpenTickets;
            _maxOpenTickets = load.MaxOpenTickets;
        }
        catch
        {
            // The queue still loads when the capacity read fails.
        }
    }

    private async Task LoadPresenceAsync()
    {
        try
        {
            var presence = await PresenceAppService.GetMyStatusAsync();
            _presenceStatus = presence.Status.ToString();
        }
        catch
        {
            _presenceStatus = nameof(AgentPresenceStatus.Offline);
        }
    }

    private async Task RunHeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        if (_heartbeatTimer is null)
        {
            return;
        }

        try
        {
            while (await _heartbeatTimer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    await PresenceAppService.HeartbeatAsync();
                }
                catch
                {
                    // Heartbeat failures are non-fatal; next tick retries.
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on dispose.
        }
    }

    private async Task OnPresenceStatusChangedAsync(string? value)
    {
        _presenceStatus = value ?? nameof(AgentPresenceStatus.Online);
        await ExecuteWithLoadingAsync(async () =>
        {
            await PresenceAppService.SetStatusAsync(new SetAgentPresenceInput
            {
                Status = Enum.TryParse<AgentPresenceStatus>(_presenceStatus, out var parsed)
                    ? parsed
                    : AgentPresenceStatus.Online
            });
        }, LoadingKeys.Presence);
    }

    private async Task ClaimTicketAsync(Guid ticketId)
    {
        await ExecuteWithLoadingAsync(
            async () =>
            {
                await TicketAppService.ClaimAsync(ticketId);
                await LoadCapacityAsync();
                await LoadQueuesAsync();
            },
            $"{LoadingKeys.Claim}:{ticketId}");
    }

    private async Task RefreshAsync()
    {
        await ExecuteWithLoadingAsync(
            async () =>
            {
                await LoadCapacityAsync();
                await LoadQueuesAsync();
            },
            LoadingKeys.LoadMine);
    }

    private Task OpenTicketAsync(Guid id)
    {
        NavigationManager.NavigateTo($"/panel/helpdesk/tickets/{id}");
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposeOnce, 1) != 0)
        {
            return;
        }

        var timerCts = Interlocked.Exchange(ref _timerCts, null);
        await DisposeCancellationSourceAsync(timerCts);
        _heartbeatTimer?.Dispose();
    }

}
