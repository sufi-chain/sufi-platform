using System.Reflection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Admin.Console;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class OperatorConsoleDisposeTests
{
    [Fact]
    public async Task DisposeAsync_IsIdempotent_WhenCalledTwice()
    {
        var hub = Substitute.For<IChatHubClientService>();
        hub.LeaveOperatorsAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        var console = new OperatorConsoleDisposeHarness(hub);
        var source = new CancellationTokenSource();
        console.SetTimerSource(source);

        await console.DisposeAsync();
        await console.DisposeAsync();

        source.IsCancellationRequested.ShouldBeTrue();
        await hub.Received(1).LeaveOperatorsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DisposeAsync_DoesNotThrow_WhenTimerSourceWasAlreadyDisposed()
    {
        var hub = Substitute.For<IChatHubClientService>();
        hub.LeaveOperatorsAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        var console = new OperatorConsoleDisposeHarness(hub);
        var source = new CancellationTokenSource();
        source.Dispose();
        console.SetTimerSource(source);

        await console.DisposeAsync();
    }

    private sealed class OperatorConsoleDisposeHarness : OperatorConsole
    {
        public OperatorConsoleDisposeHarness(IChatHubClientService hub)
        {
            HubClientService = hub;
        }

        public void SetTimerSource(CancellationTokenSource source)
        {
            typeof(OperatorConsole)
                .GetField("_timerCts", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(this, source);
        }
    }
}
