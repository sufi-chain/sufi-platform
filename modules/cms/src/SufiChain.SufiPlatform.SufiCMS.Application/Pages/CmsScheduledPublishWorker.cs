using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

/// <summary>Publishes scheduled pages and unpublishes expired ones, once a minute for every tenant.</summary>
public class CmsScheduledPublishWorker : AsyncPeriodicBackgroundWorkerBase
{
    public CmsScheduledPublishWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 60_000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        var tenantStore = services.GetRequiredService<ITenantStore>();
        var currentTenant = services.GetRequiredService<ICurrentTenant>();

        var tenantIds = new List<Guid?> { null };
        tenantIds.AddRange((await tenantStore.GetListAsync()).Where(t => t.IsActive).Select(t => (Guid?)t.Id));

        foreach (var tenantId in tenantIds)
        {
            using (currentTenant.Change(tenantId))
            {
                try
                {
                    await ProcessTenantAsync(services);
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "CMS scheduled publishing failed for tenant {TenantId}.", tenantId);
                }
            }
        }
    }

    protected virtual async Task ProcessTenantAsync(IServiceProvider services)
    {
        var unitOfWorkManager = services.GetRequiredService<IUnitOfWorkManager>();
        var pageRepository = services.GetRequiredService<IPageRepository>();
        var publisher = services.GetRequiredService<CmsPagePublisher>();
        var clock = services.GetRequiredService<IClock>();

        using var uow = unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var now = clock.Now;

        foreach (var page in await pageRepository.GetScheduledDueAsync(now))
        {
            var expiresAt = page.ExpiresAt;
            await publisher.PublishAsync(page, null, checkPermissions: false);
            page.SetExpiry(expiresAt);
            await pageRepository.UpdateAsync(page);
        }

        foreach (var page in await pageRepository.GetExpiredAsync(now))
        {
            await publisher.UnpublishAsync(page);
            page.SetExpiry(null);
            await pageRepository.UpdateAsync(page);
        }

        await uow.CompleteAsync();
    }
}
