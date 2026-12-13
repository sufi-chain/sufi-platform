using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Services;

public class TicketingHubClientService : ITicketingHubClientService, IScopedDependency
{
    private readonly NavigationManager _navigation;
    private readonly IChatHubConnectionAccessTokenProvider _accessToken;
    private readonly ICurrentTenant _currentTenant;
    private readonly IServer? _server;
    private readonly ILogger<TicketingHubClientService> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly HashSet<Guid> _tickets = new();
    private readonly HashSet<Guid> _projects = new();
    private HubConnection? _connection;
    private bool _disposed;

    public TicketingHubClientService(
        NavigationManager navigation,
        IChatHubConnectionAccessTokenProvider accessToken,
        ICurrentTenant currentTenant,
        IServiceProvider serviceProvider,
        ILogger<TicketingHubClientService> logger)
    {
        _navigation = navigation;
        _accessToken = accessToken;
        _currentTenant = currentTenant;
        _server = serviceProvider.GetService<IServer>();
        _logger = logger;
    }

    public HubConnectionState ConnectionState => _connection?.State ?? HubConnectionState.Disconnected;

    public event Func<TicketingRealtimeEventDto, Task>? TicketChanged;

    public async Task WatchTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken);
        await InvokeAsync(TicketingHubMethods.JoinTicket, ticketId, cancellationToken);
        _tickets.Add(ticketId);
    }

    public async Task UnwatchTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        _tickets.Remove(ticketId);
        if (_connection?.State == HubConnectionState.Connected)
        {
            await InvokeAsync(TicketingHubMethods.LeaveTicket, ticketId, cancellationToken);
        }
    }

    public async Task WatchProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken);
        await InvokeAsync(TicketingHubMethods.JoinProject, projectId, cancellationToken);
        _projects.Add(projectId);
    }

    public async Task UnwatchProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        _projects.Remove(projectId);
        if (_connection?.State == HubConnectionState.Connected)
        {
            await InvokeAsync(TicketingHubMethods.LeaveProject, projectId, cancellationToken);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _tickets.Clear();
        _projects.Clear();
        if (_connection != null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }

        _lock.Dispose();
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { State: HubConnectionState.Connected or HubConnectionState.Connecting or HubConnectionState.Reconnecting })
            {
                return;
            }

            if (_connection != null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }

            var hubUrl = ChatHubEndpointUrl.Resolve(
                _navigation.ToAbsoluteUri(TicketingRealtimeRoutes.Hub),
                internalBaseUrl: null,
                _server?.Features.Get<IServerAddressesFeature>()?.Addresses,
                useLoopback: !OperatingSystem.IsBrowser(),
                _currentTenant.Id);

            _connection = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                {
                    options.AccessTokenProvider = async () => await _accessToken.GetAccessTokenAsync() ?? string.Empty;
                })
                .WithAutomaticReconnect()
                .Build();

            _connection.On<TicketingRealtimeEventDto>(TicketingHubMethods.TicketChanged, async change =>
            {
                if (TicketChanged != null)
                {
                    await TicketChanged.Invoke(change);
                }
            });

            _connection.Reconnected += async _ =>
            {
                await RejoinAsync(CancellationToken.None);
            };

            await _connection.StartAsync(cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task RejoinAsync(CancellationToken cancellationToken)
    {
        foreach (var ticketId in _tickets.ToArray())
        {
            await InvokeAsync(TicketingHubMethods.JoinTicket, ticketId, cancellationToken);
        }

        foreach (var projectId in _projects.ToArray())
        {
            await InvokeAsync(TicketingHubMethods.JoinProject, projectId, cancellationToken);
        }
    }

    private async Task InvokeAsync(string method, Guid id, CancellationToken cancellationToken)
    {
        if (_connection == null)
        {
            return;
        }

        try
        {
            await _connection.InvokeAsync(method, id, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogDebug(exception, "Ticketing hub {Method} failed for {Id}.", method, id);
            throw;
        }
    }
}
