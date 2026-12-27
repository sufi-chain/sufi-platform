using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.Board;

/// <summary>
/// Subscribes the open board to its project and leaves the group when the page is disposed.
/// </summary>
public partial class TicketBoardLive
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ITicketingHubClientService? _hub;
    private Func<TicketingRealtimeEventDto, Task>? _handler;
    private Guid _watchedProjectId;
    private int _left;
    private bool _watching;

    [Parameter] public Guid ProjectId { get; set; }

    [Parameter] public EventCallback<TicketingRealtimeEventDto> Changed { get; set; }

    private ITicketingHubClientService? TicketingHub => LazyGetService(ref _hubService);
    private ITicketingHubClientService? _hubService;

    protected override async Task OnParametersSetAsync()
    {
        if (_watching && _watchedProjectId == ProjectId)
        {
            return;
        }

        await WatchAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ = LeaveOnceAsync();
        }

        base.Dispose(disposing);
    }

    protected override async ValueTask DisposeAsyncCore()
    {
        await LeaveOnceAsync();
        await base.DisposeAsyncCore();
    }

    private async Task WatchAsync()
    {
        await UnwatchAsync();
        if (ProjectId == Guid.Empty)
        {
            return;
        }

        var hub = TicketingHub;
        if (hub == null)
        {
            return;
        }

        _hub = hub;
        _handler = OnHubTicketChangedAsync;
        hub.TicketChanged += _handler;
        try
        {
            await hub.WatchProjectAsync(ProjectId);
            if (_left != 0)
            {
                await hub.UnwatchProjectAsync(ProjectId);
                hub.TicketChanged -= _handler;
                _handler = null;
                return;
            }

            _watchedProjectId = ProjectId;
            _watching = true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            hub.TicketChanged -= _handler;
            _handler = null;
            _hub = null;
            Logger.LogDebug(exception, "Ticketing board subscription failed for project {ProjectId}.", ProjectId);
        }
    }

    private async Task LeaveOnceAsync()
    {
        if (Interlocked.Exchange(ref _left, 1) != 0)
        {
            return;
        }

        await UnwatchAsync();
        _gate.Dispose();
    }

    private async Task UnwatchAsync()
    {
        if (!_watching || _hub == null)
        {
            _watching = false;
            if (_hub != null && _handler != null)
            {
                _hub.TicketChanged -= _handler;
                _handler = null;
            }

            return;
        }

        var projectId = _watchedProjectId;
        _watching = false;
        if (_handler != null)
        {
            _hub.TicketChanged -= _handler;
            _handler = null;
        }

        try
        {
            await _hub.UnwatchProjectAsync(projectId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogDebug(exception, "Ticketing board unsubscribe failed for project {ProjectId}.", projectId);
        }
    }

    private async Task OnHubTicketChangedAsync(TicketingRealtimeEventDto change)
    {
        if (!TicketBoardLivePlacement.AddressesProject(change, ProjectId))
        {
            return;
        }

        try
        {
            await _gate.WaitAsync();
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            await InvokeAsync(async () => await Changed.InvokeAsync(change));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogDebug(exception, "Ticketing board live update failed for ticket {TicketId}.", change.TicketId);
        }
        finally
        {
            try
            {
                _gate.Release();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}
