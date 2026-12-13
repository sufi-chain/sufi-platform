using Microsoft.AspNetCore.SignalR.Client;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Services;

/// <summary>
/// One circuit-scoped connection to the ticketing hub.
/// Ticket and board pages call <see cref="WatchTicketAsync"/> or <see cref="WatchProjectAsync"/>.
/// </summary>
public interface ITicketingHubClientService : IAsyncDisposable
{
    HubConnectionState ConnectionState { get; }

    event Func<TicketingRealtimeEventDto, Task>? TicketChanged;

    Task WatchTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);

    Task UnwatchTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);

    /// <param name="projectId">Empty watches tickets that have no project.</param>
    Task WatchProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task UnwatchProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
