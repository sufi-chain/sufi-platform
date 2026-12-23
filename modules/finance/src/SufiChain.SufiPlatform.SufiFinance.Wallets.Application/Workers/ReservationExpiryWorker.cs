using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class ReservationExpiryWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ReservationExpiryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory) => Timer.Period = 60 * 1000;

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        try
        {
            using var uow = services.GetRequiredService<IUnitOfWorkManager>().Begin();
            var dataFilter = services.GetRequiredService<IDataFilter>();
            var currentTenant = services.GetRequiredService<ICurrentTenant>();
            var repository = services.GetRequiredService<IWalletRepository>();
            var clock = services.GetRequiredService<IClock>();
            var guids = services.GetRequiredService<IGuidGenerator>();
            using (dataFilter.Disable<IMultiTenant>())
            {
                foreach (var wallet in await repository.GetExpiredReservationWalletsAsync(clock.Now, 200))
                {
                    using (currentTenant.Change(wallet.TenantId))
                    {
                        foreach (var reservation in wallet.Reservations
                            .Where(item => item.Status == FundReservationStatus.Active && item.ExpiresAt <= clock.Now).ToList())
                        {
                            wallet.ReleaseReservation(reservation.Id, clock.Now, guids.Create(), "ReservationExpired", expired: true);
                        }
                        await repository.UpdateAsync(wallet);
                    }
                }
            }
            await uow.CompleteAsync();
        }
        catch (Exception exception)
        {
            services.GetRequiredService<ILogger<ReservationExpiryWorker>>()
                .LogError(exception, "Wallet reservation expiry iteration failed");
        }
    }
}
