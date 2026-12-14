using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Services;

/// <summary>
/// Default <see cref="IInboxHubClientService"/> implementation connecting to
/// <see cref="InboxNotificationConsts.HubRoute"/> on the current host.
/// Connection failures are swallowed so the UI can fall back to load-on-open.
/// </summary>
public class InboxHubClientService : IInboxHubClientService, IScopedDependency
{
    protected NavigationManager NavigationManager { get; }

    protected IInboxHubConnectionAccessTokenProvider AccessTokenProvider { get; }

    protected ILogger<InboxHubClientService> Logger { get; }

    private HubConnection? _connection;

    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private bool _disposed;

    public event Func<InboxNotificationDto, long, Task>? NotificationReceived;

    public event Func<long, Task>? UnreadCountChanged;

    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public InboxHubClientService(
        NavigationManager navigationManager,
        IInboxHubConnectionAccessTokenProvider accessTokenProvider,
        ILogger<InboxHubClientService> logger)
    {
        NavigationManager = navigationManager;
        AccessTokenProvider = accessTokenProvider;
        Logger = logger;
    }

    public virtual async Task<bool> TryConnectAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            return false;
        }

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_disposed)
            {
                return false;
            }

            if (_connection is { State: HubConnectionState.Connected or HubConnectionState.Connecting or HubConnectionState.Reconnecting })
            {
                return true;
            }

            if (_connection != null)
            {
                await _connection.DisposeAsync();
            }

            var hubUrl = NavigationManager.ToAbsoluteUri(InboxNotificationConsts.HubRoute).ToString();

            _connection = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                {
                    options.AccessTokenProvider = async () =>
                        await AccessTokenProvider.GetAccessTokenAsync() ?? string.Empty;
                })
                .WithAutomaticReconnect()
                .Build();

            _connection.On<InboxNotificationDto, long>(
                InboxNotificationConsts.ClientEventNotificationReceived,
                async (notification, unreadCount) =>
                {
                    if (NotificationReceived != null)
                    {
                        await NotificationReceived.Invoke(notification, unreadCount);
                    }
                });

            _connection.On<long>(
                InboxNotificationConsts.ClientEventUnreadCountChanged,
                async unreadCount =>
                {
                    if (UnreadCountChanged != null)
                    {
                        await UnreadCountChanged.Invoke(unreadCount);
                    }
                });

            await _connection.StartAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Inbox hub connection failed; falling back to load-on-open.");
            return false;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public virtual async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await _connectionLock.WaitAsync();
        try
        {
            _disposed = true;

            if (_connection != null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }
        }
        finally
        {
            _connectionLock.Release();
        }

        GC.SuppressFinalize(this);
    }
}
