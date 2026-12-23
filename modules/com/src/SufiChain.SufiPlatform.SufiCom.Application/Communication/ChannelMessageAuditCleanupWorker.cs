using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Settings;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Deletes channel message audit rows and inbox notifications older than the configured retention window.
/// </summary>
public class ChannelMessageAuditCleanupWorker : AsyncPeriodicBackgroundWorkerBase
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public ChannelMessageAuditCleanupWorker(
        AbpAsyncTimer timer,
        IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        _serviceScopeFactory = serviceScopeFactory;
        Timer.Period = 1000 * 60 * 60 * 24;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var featureChecker = workerContext.ServiceProvider.GetRequiredService<IFeatureChecker>();
        if (!await featureChecker.IsEnabledAsync(SufiComFeatures.Names.Enable))
        {
            Logger.LogDebug("Communications feature is disabled. Skipping channel audit cleanup.");
            return;
        }

        using var scope = _serviceScopeFactory.CreateScope();
        var tenantRepository = scope.ServiceProvider.GetService<ITenantRepository>();
        var currentTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();

        var totalAuditDeleted = 0;
        var totalInboxDeleted = 0;

        using (currentTenant.Change(null))
        {
            var (auditDeleted, inboxDeleted) = await CleanupForCurrentTenantAsync(scope.ServiceProvider);
            totalAuditDeleted += auditDeleted;
            totalInboxDeleted += inboxDeleted;
        }

        if (tenantRepository != null)
        {
            var tenants = await tenantRepository.GetListAsync(includeDetails: false);
            foreach (var tenant in tenants)
            {
                using (currentTenant.Change(tenant.Id))
                {
                    var (auditDeleted, inboxDeleted) = await CleanupForCurrentTenantAsync(scope.ServiceProvider);
                    totalAuditDeleted += auditDeleted;
                    totalInboxDeleted += inboxDeleted;
                }
            }
        }

        Logger.LogInformation(
            "Channel message audit cleanup completed: {AuditDeleted} audit rows deleted, {InboxDeleted} inbox rows deleted.",
            totalAuditDeleted,
            totalInboxDeleted);
    }

    protected virtual async Task<(int AuditDeleted, int InboxDeleted)> CleanupForCurrentTenantAsync(
        IServiceProvider serviceProvider)
    {
        var settingProvider = serviceProvider.GetRequiredService<ISettingProvider>();
        var clock = serviceProvider.GetRequiredService<IClock>();
        var auditRepository = serviceProvider.GetRequiredService<IChannelMessageAuditRepository>();
        var inboxRepository = serviceProvider.GetRequiredService<IInboxNotificationRepository>();

        var retentionDays = await settingProvider.GetAsync<int>(SufiComSettings.LogRetentionDays);
        if (retentionDays <= 0)
        {
            return (0, 0);
        }

        var cutoff = clock.Now.AddDays(-retentionDays);
        var deletedAudits = await auditRepository.DeleteOlderThanAsync(cutoff);
        var deletedInbox = await inboxRepository.DeleteOldAsync(cutoff);

        Logger.LogDebug(
            "Tenant {TenantId}: deleted {DeletedAudits} audit rows and {DeletedInbox} inbox rows older than {Cutoff}.",
            serviceProvider.GetRequiredService<ICurrentTenant>().Id,
            deletedAudits,
            deletedInbox,
            cutoff);

        return (deletedAudits, deletedInbox);
    }
}
