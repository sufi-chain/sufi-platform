using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class ExchangeRateRefreshWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ExchangeRateRefreshWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory) => Timer.Period = 60 * 1000;

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        try
        {
            using var uow = workerContext.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin();
            await workerContext.ServiceProvider.GetRequiredService<ExchangeRateRefreshService>().RefreshAllAsync();
            await uow.CompleteAsync();
        }
        catch (Exception exception)
        {
            workerContext.ServiceProvider.GetRequiredService<ILogger<ExchangeRateRefreshWorker>>()
                .LogError(exception, "Exchange-rate refresh iteration failed");
        }
    }
}
