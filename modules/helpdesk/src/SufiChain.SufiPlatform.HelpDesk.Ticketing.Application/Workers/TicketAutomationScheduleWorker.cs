using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Features;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiHelpDesk.Ticketing.Workers;

public class TicketAutomationScheduleWorker : AsyncPeriodicBackgroundWorkerBase
{
    public TicketAutomationScheduleWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 60 * 1000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var serviceProvider = workerContext.ServiceProvider;
        var features = serviceProvider.GetRequiredService<IFeatureChecker>();
        if (!await features.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing))
        {
            return;
        }

        var logger = serviceProvider.GetRequiredService<ILogger<TicketAutomationScheduleWorker>>();
        var unitOfWorkManager = serviceProvider.GetRequiredService<IUnitOfWorkManager>();
        try
        {
            using var unitOfWork = unitOfWorkManager.Begin();
            var engine = serviceProvider.GetRequiredService<IUserTicketAutomationEngine>();
            var clock = serviceProvider.GetRequiredService<IClock>();
            await engine.RunScheduledAsync(clock.Now);
            await unitOfWork.CompleteAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ticket automation schedule iteration failed");
        }
    }
}
