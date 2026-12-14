using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

public class ChatHubDisposedLockTests
{
    [Fact]
    public async Task JoinHooshvareHub_AfterCircuitDispose_DoesNotThrowObjectDisposed()
    {
        var hub = new ChatHubClientService(new StubHubUrl(), new StubAccessToken(), new StubLogger());
        await hub.DisposeAsync();
        await hub.EnsureConnectedAsync();
    }

    private sealed class StubHubUrl : IChatHubUrlResolver
    {
        public string GetHubUrl() => "http://127.0.0.1/signalr/chat";
    }

    private sealed class StubAccessToken : IChatHubConnectionAccessTokenProvider
    {
        public Task<string?> GetAccessTokenAsync() => Task.FromResult<string?>(null);
    }

    private sealed class StubLogger : ILogger<ChatHubClientService>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => false;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
        }
    }
}
