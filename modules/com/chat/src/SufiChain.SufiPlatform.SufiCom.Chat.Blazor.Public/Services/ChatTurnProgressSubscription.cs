using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

/// <summary>Owns one transient progress group, never the shared hub connection.</summary>
public sealed class ChatTurnProgressSubscription : IAsyncDisposable
{
    private readonly IChatHubClientService _hub;
    private readonly Func<ChatAssistantProgressDto, Task> _onProgress;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _membershipLock = new(1, 1);
    private volatile bool _disposed;

    public Guid TurnId { get; } = Guid.NewGuid();

    private ChatTurnProgressSubscription(IChatHubClientService hub,
        Func<ChatAssistantProgressDto, Task> onProgress, ILogger logger)
    {
        _hub = hub;
        _onProgress = onProgress;
        _logger = logger;
    }

    public static async Task<ChatTurnProgressSubscription> StartAsync(IChatHubClientService hub,
        Func<ChatAssistantProgressDto, Task> onProgress, ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var subscription = new ChatTurnProgressSubscription(hub, onProgress, logger);
        subscription._hub.AssistantProgress += subscription.OnProgressAsync;
        subscription._hub.Reconnected += subscription.OnReconnectedAsync;
        try
        {
            await subscription.JoinAsync(cancellationToken);
            return subscription;
        }
        catch
        {
            await subscription.DisposeAsync();
            throw;
        }
    }

    private Task OnProgressAsync(ChatAssistantProgressDto progress)
        => !_disposed && progress.TurnId == TurnId ? _onProgress(progress) : Task.CompletedTask;

    private async Task OnReconnectedAsync(string? connectionId)
    {
        try { await JoinAsync(CancellationToken.None); }
        catch (Exception exception) { _logger.LogWarning(exception, "Could not rejoin hooshvare progress turn {TurnId}.", TurnId); }
    }

    private async Task JoinAsync(CancellationToken cancellationToken)
    {
        await _membershipLock.WaitAsync(cancellationToken);
        try
        {
            if (!_disposed) await _hub.JoinHooshvareTurnAsync(TurnId, cancellationToken);
        }
        finally { _membershipLock.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        await _membershipLock.WaitAsync();
        try
        {
            if (_disposed) return;
            _disposed = true;
            _hub.AssistantProgress -= OnProgressAsync;
            _hub.Reconnected -= OnReconnectedAsync;
            try { await _hub.LeaveHooshvareTurnAsync(TurnId); }
            catch (Exception exception) { _logger.LogWarning(exception, "Could not leave hooshvare progress turn {TurnId}.", TurnId); }
        }
        finally { _membershipLock.Release(); }
    }
}
