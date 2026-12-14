using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class InboundEmailWorker : AsyncPeriodicBackgroundWorkerBase
{
    private static readonly TimeSpan MaximumRetryDelay = TimeSpan.FromMinutes(15);
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly ConcurrentDictionary<Guid, RetryState> _retryStates = new();

    public InboundEmailWorker(
        AbpAsyncTimer timer,
        IServiceScopeFactory serviceScopeFactory,
        IHostApplicationLifetime applicationLifetime)
        : base(timer, serviceScopeFactory)
    {
        _applicationLifetime = applicationLifetime;
        Timer.Period = 1000 * 60;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        // Host mailbox first (sufi-chain#458), then every tenant.
        await ProcessTenantAsync(workerContext, null);

        var tenantRepository = workerContext.ServiceProvider.GetRequiredService<ITenantRepository>();
        var tenants = await tenantRepository.GetListAsync(includeDetails: false);

        foreach (var tenant in tenants)
        {
            if (_applicationLifetime.ApplicationStopping.IsCancellationRequested)
            {
                return;
            }

            await ProcessTenantAsync(workerContext, tenant.Id);
        }
    }

    protected virtual async Task ProcessTenantAsync(PeriodicBackgroundWorkerContext workerContext, Guid? tenantId)
    {
        var retryKey = tenantId ?? Guid.Empty;
        if (_retryStates.TryGetValue(retryKey, out var retryState) &&
            retryState.RetryAfter > DateTimeOffset.UtcNow)
        {
            return;
        }

        using var scope = ServiceScopeFactory.CreateScope();
        var currentTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        using var tenantChange = currentTenant.Change(tenantId);
        EmailChannelConnectorRuntimeSettings? settings = null;

        try
        {
            var settingsReader = scope.ServiceProvider.GetRequiredService<IEmailChannelConnectorSettingsReader>();
            settings = await settingsReader.GetAsync(_applicationLifetime.ApplicationStopping);
            if (!settings.IsInboundConfigured)
            {
                return;
            }

            var processor = scope.ServiceProvider.GetRequiredService<InboundEmailProcessor>();
            await processor.ProcessAsync(
                settings,
                tenantId,
                _applicationLifetime.ApplicationStopping);
            _retryStates.TryRemove(retryKey, out _);
        }
        catch (OperationCanceledException) when (_applicationLifetime.ApplicationStopping.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            var failure = _retryStates.AddOrUpdate(
                retryKey,
                _ => new RetryState(1, DateTimeOffset.UtcNow.AddMinutes(1)),
                (_, current) =>
                {
                    var failureCount = current.FailureCount + 1;
                    var delayMinutes = Math.Min(
                        MaximumRetryDelay.TotalMinutes,
                        Math.Pow(2, Math.Min(failureCount - 1, 4)));
                    return new RetryState(
                        failureCount,
                        DateTimeOffset.UtcNow.AddMinutes(delayMinutes));
                });

            Logger.LogError(
                ex,
                "Chat inbound email worker failed for tenant {TenantId} using {Protocol} endpoint {Host}:{Port}; retry after {RetryAfter} (failure {FailureCount})",
                tenantId,
                settings?.InboundProtocol,
                settings?.InboundHost,
                settings?.InboundPort,
                failure.RetryAfter,
                failure.FailureCount);
        }
    }

    private sealed record RetryState(int FailureCount, DateTimeOffset RetryAfter);
}
