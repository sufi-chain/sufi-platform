using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Workers;

/// <summary>
/// Periodic idle-session sweep. Every <see cref="LiveChatConsts.SweepWorkerPeriodMinutes"/>
/// minutes it asks <see cref="ILiveChatSessionSweepService"/> to close open LiveChat
/// sessions idle past the configured thresholds (waiting 30m, active 24h). The sweep
/// service handles its own unit of work and per-session error isolation; this worker only
/// resolves it from a scope and invokes it. Mirrors <c>SlaScannerWorker</c>.
/// </summary>
public class LiveChatSessionSweepWorker : AsyncPeriodicBackgroundWorkerBase
{
    public LiveChatSessionSweepWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = LiveChatConsts.SweepWorkerPeriodMinutes * 60 * 1000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var logger = workerContext.ServiceProvider.GetRequiredService<ILogger<LiveChatSessionSweepWorker>>();

        try
        {
            var sweepService = workerContext.ServiceProvider
                .GetRequiredService<ILiveChatSessionSweepService>();

            var result = await sweepService.CloseStaleSessionsAsync(new CloseStaleSessionsInput());

            if (result.ClosedCount > 0)
            {
                logger.LogInformation("LiveChat idle-session sweep closed {ClosedCount} stale session(s).", result.ClosedCount);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "LiveChat idle-session sweep iteration failed");
        }
    }
}
