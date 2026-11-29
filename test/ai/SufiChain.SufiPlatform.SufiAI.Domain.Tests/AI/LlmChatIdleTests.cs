using System.Diagnostics;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI;

public class LlmChatIdleTests
{
    [Fact]
    public async Task Silence_cancels_and_a_live_stream_does_not()
    {
        // CancelAfter follows the system clock and cannot take a TimeProvider.
        // A loaded runner can resume Task.Delay long after the requested wait,
        // so the idle budget stays multi-second and each heartbeat is a small
        // fraction of it. The live window is longer than that budget: the token
        // stays open only when Arm keeps resetting the timer.
        var silence = TimeSpan.FromSeconds(2);
        using (var silent = new LlmChatIdle(CancellationToken.None, silence))
        {
            var waited = Stopwatch.StartNew();
            var deadline = silence + TimeSpan.FromSeconds(4);
            while (!silent.Token.IsCancellationRequested && waited.Elapsed < deadline)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50));
            }

            Assert.True(silent.Token.IsCancellationRequested);
            Assert.True(
                waited.Elapsed + TimeSpan.FromMilliseconds(500) >= silence,
                $"Silence cancelled after {waited.Elapsed.TotalMilliseconds:0} ms; idle budget is {silence.TotalMilliseconds:0} ms.");
        }

        var idle = TimeSpan.FromSeconds(8);
        var heartbeat = TimeSpan.FromMilliseconds(100);
        var window = idle + TimeSpan.FromSeconds(4);
        using var live = new LlmChatIdle(CancellationToken.None, idle);
        var started = Stopwatch.StartNew();
        while (started.Elapsed < window)
        {
            await Task.Delay(heartbeat);
            Assert.False(
                live.Token.IsCancellationRequested,
                $"Idle token cancelled {started.Elapsed.TotalMilliseconds:0} ms into a {window.TotalMilliseconds:0} ms window (idle {idle.TotalMilliseconds:0} ms, heartbeat {heartbeat.TotalMilliseconds:0} ms).");
            live.Arm();
        }
    }

    [Fact]
    public async Task Zero_idle_does_not_cancel_and_the_caller_still_can()
    {
        using var open = new LlmChatIdle(CancellationToken.None, Timeout.InfiniteTimeSpan);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        Assert.False(open.Token.IsCancellationRequested);

        using var caller = new CancellationTokenSource();
        using var linked = new LlmChatIdle(caller.Token, Timeout.InfiniteTimeSpan);
        caller.Cancel();
        Assert.True(linked.Token.IsCancellationRequested);
    }
}
