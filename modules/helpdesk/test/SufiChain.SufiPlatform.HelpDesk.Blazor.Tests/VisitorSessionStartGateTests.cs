using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Public;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor;

public class VisitorSessionStartGateTests
{
    [Fact]
    public async Task SendBeforeStartCompletes_AwaitsSingleStart_NoDoubleSession()
    {
        var gate = new VisitorSessionStartGate();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = gate.RunAsync(async () =>
        {
            started.TrySetResult();
            await release.Task;
        });
        await started.Task;
        var second = gate.RunAsync(() => Task.CompletedTask);

        Assert.Same(first, second);
        Assert.Equal(1, gate.Starts);

        release.TrySetResult();
        await first;
        Assert.Equal(1, gate.Starts);
    }
}
