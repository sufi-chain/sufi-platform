namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

/// <summary>
/// Keeps one chat session group joined across hub reconnects.
/// SignalR drops group membership when the connection drops. A refused join is reported
/// as <c>false</c> so the caller does not treat the session as live.
/// </summary>
public sealed class ChatHubSessionSubscription : IAsyncDisposable
{
    private readonly IChatHubClientService _hub;
    private readonly Func<Task>? _afterRejoin;

    public ChatHubSessionSubscription(IChatHubClientService hub, Func<Task>? afterRejoin = null)
    {
        _hub = hub ?? throw new ArgumentNullException(nameof(hub));
        _afterRejoin = afterRejoin;
        _hub.Reconnected += OnReconnectedAsync;
        _hub.ConnectionClosed += OnConnectionClosedAsync;
    }

    public Guid? SessionId { get; private set; }

    public string? AnonymousVisitorId { get; private set; }

    public bool IsJoined { get; private set; }

    public async Task<bool> JoinAsync(
        Guid sessionId,
        string? anonymousVisitorId,
        CancellationToken cancellationToken = default)
    {
        SessionId = sessionId;
        AnonymousVisitorId = anonymousVisitorId;
        await _hub.EnsureConnectedAsync(cancellationToken);
        IsJoined = await _hub.JoinSessionAsync(sessionId, anonymousVisitorId, cancellationToken);
        return IsJoined;
    }

    /// <summary>
    /// Drops the remembered session so a later reconnect does not rejoin a closed chat.
    /// </summary>
    public void Forget()
    {
        IsJoined = false;
        SessionId = null;
        AnonymousVisitorId = null;
    }

    public async ValueTask DisposeAsync()
    {
        _hub.Reconnected -= OnReconnectedAsync;
        _hub.ConnectionClosed -= OnConnectionClosedAsync;

        if (!IsJoined || SessionId is not Guid sessionId)
        {
            return;
        }

        IsJoined = false;
        try
        {
            await _hub.LeaveSessionAsync(sessionId);
        }
        catch (Exception)
        {
            // The circuit or hub may already be gone.
        }
    }

    private Task OnConnectionClosedAsync(Exception? error)
    {
        IsJoined = false;
        return Task.CompletedTask;
    }

    private async Task OnReconnectedAsync(string? connectionId)
    {
        if (SessionId is not Guid sessionId)
        {
            return;
        }

        IsJoined = await _hub.JoinSessionAsync(sessionId, AnonymousVisitorId);
        if (IsJoined && _afterRejoin != null)
        {
            await _afterRejoin();
        }
    }
}
