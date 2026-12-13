using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatHubClientServiceJoinTests : IAsyncLifetime
{
    private WebApplication? _app;
    private JoinGate? _gate;
    private string _hubUrl = string.Empty;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = Path.GetTempPath(),
            EnvironmentName = "Development",
            ApplicationName = typeof(ChatHubClientServiceJoinTests).Assembly.GetName().Name
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        _gate = new JoinGate();
        builder.Services.AddSingleton(_gate);
        builder.Services.AddSignalR();
        _app = builder.Build();
        _app.MapHub<ProbeChatHub>("/signalr-hubs/chat");
        await _app.StartAsync();

        var addresses = _app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()?
            .Addresses;
        _hubUrl = addresses?.FirstOrDefault()
                  ?? throw new InvalidOperationException("The probe hub did not bind a local address.");
    }

    public async Task DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }

    [Fact]
    public async Task Refused_hub_join_returns_false()
    {
        _gate!.Refuse = true;
        await using var client = CreateClient();

        var joined = await client.JoinSessionAsync(Guid.NewGuid(), "visitor-token");

        Assert.False(joined);
        Assert.Equal(1, _gate.Joins);
    }

    [Fact]
    public async Task Accepted_hub_join_returns_true()
    {
        _gate!.Refuse = false;
        await using var client = CreateClient();

        var joined = await client.JoinSessionAsync(Guid.NewGuid(), "visitor-token");

        Assert.True(joined);
        Assert.Equal(1, _gate.Joins);
    }

    private ChatHubClientService CreateClient() =>
        new(
            new FixedHubUrl(_hubUrl + "/signalr-hubs/chat"),
            new EmptyAccessToken(),
            NullLogger<ChatHubClientService>.Instance);

    private sealed class JoinGate
    {
        public bool Refuse { get; set; }

        public int Joins { get; set; }
    }

    private sealed class ProbeChatHub : Hub
    {
        private readonly JoinGate _gate;

        public ProbeChatHub(JoinGate gate)
        {
            _gate = gate;
        }

        public Task JoinSessionGroupAsync(Guid sessionId, string? anonymousVisitorId = null)
        {
            _gate.Joins++;
            if (_gate.Refuse)
            {
                throw new HubException("Unauthorized chat session access.");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FixedHubUrl : IChatHubUrlResolver
    {
        private readonly string _url;

        public FixedHubUrl(string url)
        {
            _url = url;
        }

        public string GetHubUrl() => _url;
    }

    private sealed class EmptyAccessToken : IChatHubConnectionAccessTokenProvider
    {
        public Task<string?> GetAccessTokenAsync() => Task.FromResult<string?>(null);
    }
}
