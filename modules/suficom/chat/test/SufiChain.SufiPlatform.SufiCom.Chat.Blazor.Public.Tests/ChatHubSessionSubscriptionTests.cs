using Microsoft.AspNetCore.SignalR.Client;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatHubSessionSubscriptionTests
{
    [Fact]
    public async Task Refused_join_is_not_treated_as_joined()
    {
        var hub = new FakeChatHub { JoinResult = false };
        await using var subscription = new ChatHubSessionSubscription(hub);

        var joined = await subscription.JoinAsync(Guid.NewGuid(), "visitor-token");

        Assert.False(joined);
        Assert.False(subscription.IsJoined);
        Assert.Equal(1, hub.JoinCount);
    }

    [Fact]
    public async Task Reconnect_rejoins_the_same_session_and_reloads_after_success()
    {
        var hub = new FakeChatHub { JoinResult = true };
        var reloads = 0;
        var sessionId = Guid.NewGuid();
        await using var subscription = new ChatHubSessionSubscription(hub, () =>
        {
            reloads++;
            return Task.CompletedTask;
        });

        Assert.True(await subscription.JoinAsync(sessionId, "visitor-token"));

        await hub.RaiseClosedAsync();
        Assert.False(subscription.IsJoined);
        Assert.Equal(sessionId, subscription.SessionId);

        await hub.RaiseReconnectedAsync();

        Assert.True(subscription.IsJoined);
        Assert.Equal(2, hub.JoinCount);
        Assert.Equal("visitor-token", hub.LastAnonymousVisitorId);
        Assert.Equal(1, reloads);
    }

    [Fact]
    public async Task Reconnect_after_a_refused_rejoin_does_not_reload()
    {
        var hub = new FakeChatHub { JoinResult = true };
        var reloads = 0;
        await using var subscription = new ChatHubSessionSubscription(hub, () =>
        {
            reloads++;
            return Task.CompletedTask;
        });

        await subscription.JoinAsync(Guid.NewGuid(), "visitor-token");
        hub.JoinResult = false;

        await hub.RaiseReconnectedAsync();

        Assert.False(subscription.IsJoined);
        Assert.Equal(0, reloads);
    }

    [Fact]
    public async Task Forgotten_session_is_not_rejoined()
    {
        var hub = new FakeChatHub { JoinResult = true };
        await using var subscription = new ChatHubSessionSubscription(hub);
        await subscription.JoinAsync(Guid.NewGuid(), "visitor-token");

        subscription.Forget();
        await hub.RaiseReconnectedAsync();

        Assert.Equal(1, hub.JoinCount);
        Assert.False(subscription.IsJoined);
    }

#pragma warning disable CS0067
    private sealed class FakeChatHub : IChatHubClientService
    {
        public bool JoinResult { get; set; }

        public int JoinCount { get; private set; }

        public string? LastAnonymousVisitorId { get; private set; }

        public HubConnectionState ConnectionState => HubConnectionState.Connected;

        public event Func<ChatMessageDto, Task>? MessageReceived;
        public event Func<ChatSessionDto, Task>? SessionUpdated;
        public event Func<ChatUsageCheckResultDto, Task>? UsageLimitExceeded;
        public event Func<ChatAssistantProgressDto, Task>? AssistantProgress;
        public event Func<Task>? QueueChanged;
        public event Func<ChatTypingDto, Task>? TypingChanged;
        public event Func<Exception?, Task>? ConnectionClosed;
        public event Func<string?, Task>? Reconnected;

        public Task RaiseClosedAsync() => ConnectionClosed?.Invoke(new InvalidOperationException("dropped")) ?? Task.CompletedTask;

        public Task RaiseReconnectedAsync() => Reconnected?.Invoke("connection-2") ?? Task.CompletedTask;

        public Task EnsureConnectedAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task JoinHooshvareTurnAsync(Guid turnId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task LeaveHooshvareTurnAsync(Guid turnId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<bool> JoinSessionAsync(Guid sessionId, string? anonymousVisitorId = null, CancellationToken cancellationToken = default)
        {
            JoinCount++;
            LastAnonymousVisitorId = anonymousVisitorId;
            return Task.FromResult(JoinResult);
        }

        public Task LeaveSessionAsync(Guid sessionId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task JoinOperatorSessionAsync(Guid sessionId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task LeaveOperatorSessionAsync(Guid sessionId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task JoinOperatorsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task LeaveOperatorsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public event Func<ChatTypingDto, Task>? VisitorTypingChanged;
        public Task NotifyTypingAsync(Guid sessionId, bool isTyping, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task NotifyVisitorTypingAsync(
            Guid sessionId,
            bool isTyping,
            string? anonymousVisitorId = null,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
#pragma warning restore CS0067
}
