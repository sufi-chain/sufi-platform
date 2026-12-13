using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class GatewayHealthWorker : AsyncPeriodicBackgroundWorkerBase
{
    public GatewayHealthWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 15 * 60 * 1000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<GatewayHealthWorker>>();
        try
        {
            using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin();
            var dataFilter = services.GetRequiredService<IDataFilter>();
            using (dataFilter.Disable<IMultiTenant>())
            {
                var repository = services.GetRequiredService<IGatewayConfigRepository>();
                var registry = services.GetRequiredService<ISufiPaymentProviderRegistry>();
                var clock = services.GetRequiredService<IClock>();
                var guids = services.GetRequiredService<IGuidGenerator>();
                var gateways = await repository.GetListAsync();
                foreach (var gateway in gateways.Where(item => item.IsActive))
                {
                    gateway.SetHealth(IsHealthy(registry, gateway), clock.Now, guids.Create());
                    await repository.UpdateAsync(gateway);
                }
            }

            await unitOfWork.CompleteAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Gateway health worker iteration failed");
        }
    }

    private static bool IsHealthy(ISufiPaymentProviderRegistry registry, GatewayConfig gateway)
    {
        try
        {
            if (!registry.IsEnabled(gateway.ProviderKey) || !registry.IsEnvironmentAllowed(gateway.Environment))
            {
                return false;
            }

            var descriptor = registry.GetDescriptor(gateway.ProviderKey);
            if (descriptor.IsSandboxOnly && gateway.Environment == GatewayEnvironment.Production)
            {
                return false;
            }

            registry.GetProvider(gateway.ProviderKey);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
