using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

/// <summary>
/// Used when the HTTP host has not replaced this with the SignalR publisher.
/// </summary>
[Dependency(TryRegister = true)]
public class NullTicketingRealtimePublisher : ITicketingRealtimePublisher, ISingletonDependency
{
    public Task PublishAsync(TicketingRealtimeEventDto change, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
