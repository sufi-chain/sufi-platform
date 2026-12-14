using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

/// <summary>
/// Hourly close of assistant sessions that were opened and never received a message.
/// </summary>
public class EmptyAssistantSessionSweepWorker : AsyncPeriodicBackgroundWorkerBase
{
    public EmptyAssistantSessionSweepWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 60 * 60 * 1000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var logger = workerContext.ServiceProvider.GetRequiredService<ILogger<EmptyAssistantSessionSweepWorker>>();
        try
        {
            var sweep = workerContext.ServiceProvider.GetRequiredService<EmptyAssistantSessionSweep>();
            var closed = await sweep.SweepAsync(dryRun: false);
            if (closed > 0)
            {
                logger.LogInformation("Empty assistant session sweep closed {ClosedCount} session(s).", closed);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Empty assistant session sweep failed.");
        }
    }
}
