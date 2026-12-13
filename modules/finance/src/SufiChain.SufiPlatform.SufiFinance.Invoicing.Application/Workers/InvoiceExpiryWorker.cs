using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Guids;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class InvoiceExpiryWorker : AsyncPeriodicBackgroundWorkerBase
{
    public InvoiceExpiryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory) => Timer.Period = 60 * 1000;

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        try
        {
            using var uow = services.GetRequiredService<IUnitOfWorkManager>().Begin();
            var repository = services.GetRequiredService<IInvoiceRepository>();
            var clock = services.GetRequiredService<IClock>();
            var guids = services.GetRequiredService<IGuidGenerator>();
            foreach (var invoice in await repository.GetExpiredInvoicesAsync(clock.Now, 200))
            {
                invoice.Expire(clock.Now, guids.Create());
                await repository.UpdateAsync(invoice);
            }
            await uow.CompleteAsync();
        }
        catch (Exception exception)
        {
            services.GetRequiredService<ILogger<InvoiceExpiryWorker>>()
                .LogError(exception, "Invoice expiry worker iteration failed");
        }
    }
}
