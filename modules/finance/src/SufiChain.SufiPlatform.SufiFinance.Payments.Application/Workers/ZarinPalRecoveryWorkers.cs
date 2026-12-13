using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class PaymentVerifyRetryWorker : AsyncPeriodicBackgroundWorkerBase
{
    public PaymentVerifyRetryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ZarinPalRecoveryPeriods.MillisecondsFromMinutes(
            int.Parse(ZarinPalRecoverySettings.VerifyRetryPeriodMinutesDefault, System.Globalization.CultureInfo.InvariantCulture));
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<PaymentVerifyRetryWorker>>();
        try
        {
            var options = await services.GetRequiredService<ZarinPalRecoverySettingsReader>().GetAsync();
            Timer.Period = options.VerifyRetryPeriodMilliseconds;
            using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin();
            await services.GetRequiredService<ZarinPalRecoveryCoordinator>().RetryVerifyingAsync(workerContext.CancellationToken);
            await unitOfWork.CompleteAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Payment verification retry worker iteration failed");
        }
    }
}

public class PaymentExpiryWorker : AsyncPeriodicBackgroundWorkerBase
{
    public PaymentExpiryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ZarinPalRecoveryPeriods.MillisecondsFromSeconds(
            int.Parse(ZarinPalRecoverySettings.ExpiryScanPeriodSecondsDefault, System.Globalization.CultureInfo.InvariantCulture));
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<PaymentExpiryWorker>>();
        try
        {
            var options = await services.GetRequiredService<ZarinPalRecoverySettingsReader>().GetAsync();
            Timer.Period = options.ExpiryScanPeriodMilliseconds;
            using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin();
            await services.GetRequiredService<ZarinPalRecoveryCoordinator>().ExpireDueAsync(workerContext.CancellationToken);
            await services.GetRequiredService<ManualTransferExpiry>().ExpireStaleAsync(workerContext.CancellationToken);
            await unitOfWork.CompleteAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Payment expiry worker iteration failed");
        }
    }
}

public class ZarinPalUnverifiedInquiryWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ZarinPalUnverifiedInquiryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ZarinPalRecoveryPeriods.MillisecondsFromMinutes(
            int.Parse(ZarinPalRecoverySettings.InquiryPeriodMinutesDefault, System.Globalization.CultureInfo.InvariantCulture));
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<ZarinPalUnverifiedInquiryWorker>>();
        try
        {
            var options = await services.GetRequiredService<ZarinPalRecoverySettingsReader>().GetAsync();
            Timer.Period = options.InquiryPeriodMilliseconds;
            if (!options.Enabled)
            {
                return;
            }

            var cache = services.GetRequiredService<IDistributedCache>();
            var clock = services.GetRequiredService<IClock>();
            var last = await cache.GetStringAsync(ZarinPalRecoverySchedule.InquiryCacheKey, workerContext.CancellationToken);
            if (DateTime.TryParse(last, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var lastAt)
                && clock.Now - lastAt < TimeSpan.FromMinutes(options.InquiryPeriodMinutes))
            {
                return;
            }

            using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin();
            await services.GetRequiredService<ZarinPalRecoveryCoordinator>().InquireAsync(workerContext.CancellationToken);
            await unitOfWork.CompleteAsync();
            await cache.SetStringAsync(
                ZarinPalRecoverySchedule.InquiryCacheKey,
                ZarinPalRecoverySchedule.AsUtc(clock.Now).ToString("o", System.Globalization.CultureInfo.InvariantCulture),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(options.InquiryPeriodMinutes)
                },
                workerContext.CancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "ZarinPal unverified inquiry worker iteration failed");
        }
    }
}

public class ZarinPalReconciliationWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ZarinPalReconciliationWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ZarinPalRecoveryPeriods.MillisecondsFromMinutes(
            int.Parse(ZarinPalRecoverySettings.ReconciliationCheckPeriodMinutesDefault, System.Globalization.CultureInfo.InvariantCulture));
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<ZarinPalReconciliationWorker>>();
        try
        {
            var reader = services.GetRequiredService<ZarinPalRecoverySettingsReader>();
            var options = await reader.GetAsync();
            Timer.Period = options.ReconciliationCheckPeriodMilliseconds;
            if (!options.Enabled)
            {
                return;
            }

            var clock = services.GetRequiredService<IClock>();
            var reportDay = ZarinPalRecoverySchedule.PreviousTehranDay(clock.Now);
            if (!ZarinPalRecoverySchedule.IsReconciliationDue(clock.Now, options.ReconciliationHour, reportDay))
            {
                return;
            }

            var cache = services.GetRequiredService<IDistributedCache>();
            var cacheKey = ZarinPalRecoverySchedule.ReconciliationCacheKeyPrefix + reportDay;
            if (await cache.GetStringAsync(cacheKey, workerContext.CancellationToken) == "done")
            {
                return;
            }

            using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin();
            var runs = await services.GetRequiredService<ZarinPalRecoveryCoordinator>()
                .ReconcileDueGatewaysAsync(workerContext.CancellationToken);
            await unitOfWork.CompleteAsync();
            if (runs.Count > 0 && runs.All(run => run.Status == ZarinPalReconciliationStatus.Completed))
            {
                await cache.SetStringAsync(
                    cacheKey,
                    "done",
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = ZarinPalRecoverySchedule.UntilNextReconciliation(
                            clock.Now,
                            options.ReconciliationHour,
                            options.ReconciliationCheckPeriodMinutes)
                    },
                    workerContext.CancellationToken);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "ZarinPal reconciliation worker iteration failed");
        }
    }
}
