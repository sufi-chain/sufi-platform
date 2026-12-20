using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Dashboard.Permissions;
using Volo.Abp.Caching;
using Volo.Abp.Features;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Aggregates authorized per-module activity stats for the main panel dashboard.
/// Each module is gated by its own permission; unauthorized modules are omitted.
/// Results are cached in the distributed cache with a short TTL.
/// </summary>
[Authorize(DashboardPermissions.Dashboard.View)]
public class SufiDashboardAppService : SufiApplicationService, IDashboardAppService
{
    public const int ProviderTimeoutSeconds = 4;

    private readonly IEnumerable<IModuleStatsProvider> _providers;
    private readonly IDistributedCache<DashboardStatsCacheItem> _cache;

    public SufiDashboardAppService(
        IEnumerable<IModuleStatsProvider> providers,
        IDistributedCache<DashboardStatsCacheItem> cache)
    {
        _providers = providers;
        _cache = cache;
    }

    public virtual async Task<DashboardStatsDto> GetAsync(
        GetDashboardInput input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (fromUtc, toUtc) = ResolveWindow(input);

        var visible = await GetVisibleProvidersAsync(cancellationToken);
        var visibleModules = visible.Select(provider => provider.Module).ToArray();
        var cacheKey = BuildCacheKey(fromUtc, toUtc, visibleModules);
        var cacheMinutes = await GetCacheMinutesAsync(cancellationToken);

        var item = await _cache.GetOrAddAsync(
            cacheKey,
            async () => new DashboardStatsCacheItem
            {
                Stats = await ComputeAsync(visible, fromUtc, toUtc, cancellationToken)
            },
            () => new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(cacheMinutes)
            },
            token: cancellationToken);

        return FilterToVisible(item?.Stats, fromUtc, toUtc, visibleModules);
    }

    [Authorize(DashboardPermissions.Dashboard.ViewBI)]
    public virtual async Task<StatsCatalogDto> GetStatsCatalogAsync(
        CancellationToken cancellationToken = default)
    {
        var catalog = new StatsCatalogDto { GeneratedAtUtc = Clock.Now.ToUniversalTime() };

        foreach (var provider in _providers.OrderBy(p => p.Order))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!await CanExposeAsync(provider))
            {
                continue;
            }

            try
            {
                foreach (var metric in provider.GetCatalogMetrics())
                {
                    metric.Module = provider.Module;
                    metric.RequiredPermission = provider.RequiredPermission;
                    catalog.Metrics.Add(metric);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellationToken);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    exception,
                    "Dashboard metric catalog provider {DashboardModule} failed.",
                    provider.Module);
            }
        }

        return catalog;
    }

    private async Task<List<IModuleStatsProvider>> GetVisibleProvidersAsync(CancellationToken cancellationToken)
    {
        var visible = new List<IModuleStatsProvider>();
        foreach (var provider in _providers.OrderBy(p => p.Order))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await CanExposeAsync(provider))
            {
                visible.Add(provider);
            }
        }

        return visible;
    }

    protected virtual async Task<bool> CanExposeAsync(IModuleStatsProvider provider)
    {
        if (string.IsNullOrWhiteSpace(provider.RequiredPermission)
            || !await AuthorizationService.IsGrantedAsync(provider.RequiredPermission))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(provider.RequiredFeature))
        {
            return true;
        }

        return await FeatureChecker.IsEnabledAsync(provider.RequiredFeature);
    }

    private static DashboardStatsDto FilterToVisible(
        DashboardStatsDto? stats,
        DateTime fromUtc,
        DateTime toUtc,
        IReadOnlyCollection<string> visibleModules)
    {
        var allowed = new HashSet<string>(visibleModules, StringComparer.Ordinal);
        return new DashboardStatsDto
        {
            FromUtc = stats?.FromUtc ?? fromUtc,
            ToUtc = stats?.ToUtc ?? toUtc,
            GeneratedAtUtc = stats?.GeneratedAtUtc ?? DateTime.UtcNow,
            Modules = stats?.Modules.Where(module => allowed.Contains(module.Module)).ToList()
                ?? new List<ModuleStatsDto>()
        };
    }

    private async Task<DashboardStatsDto> ComputeAsync(
        IEnumerable<IModuleStatsProvider> providers,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        var dto = new DashboardStatsDto
        {
            FromUtc = fromUtc,
            ToUtc = toUtc,
            GeneratedAtUtc = Clock.Now.ToUniversalTime()
        };

        var loads = providers.Select(provider => LoadProviderAsync(provider, fromUtc, toUtc, cancellationToken)).ToArray();
        var modules = await Task.WhenAll(loads);
        foreach (var module in modules)
        {
            if (module != null)
            {
                dto.Modules.Add(module);
            }
        }

        return dto;
    }

    private async Task<ModuleStatsDto?> LoadProviderAsync(
        IModuleStatsProvider provider,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ProviderTimeoutSeconds));
        var elapsed = Stopwatch.StartNew();

        try
        {
            var module = await provider
                .GetStatsAsync(fromUtc, toUtc, timeout.Token)
                .WaitAsync(TimeSpan.FromSeconds(ProviderTimeoutSeconds), cancellationToken);
            if (elapsed.ElapsedMilliseconds > 1000)
            {
                Logger.LogInformation(
                    "Dashboard stats provider {DashboardModule} took {ElapsedMs}ms.",
                    provider.Module,
                    elapsed.ElapsedMilliseconds);
            }

            return module;
        }
        catch (TimeoutException)
        {
            Logger.LogWarning(
                "Dashboard stats provider {DashboardModule} exceeded {TimeoutSeconds}s and was skipped.",
                provider.Module,
                ProviderTimeoutSeconds);
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            Logger.LogWarning(
                "Dashboard stats provider {DashboardModule} exceeded {TimeoutSeconds}s and was skipped.",
                provider.Module,
                ProviderTimeoutSeconds);
            return null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(
                exception,
                "Dashboard stats provider {DashboardModule} failed for window {FromUtc} to {ToUtc}.",
                provider.Module,
                fromUtc,
                toUtc);
            return EmptyModule(provider);
        }
    }

    private static ModuleStatsDto EmptyModule(IModuleStatsProvider provider)
    {
        return new ModuleStatsDto
        {
            Module = provider.Module,
            DisplayNameKey = provider.DisplayNameKey,
            Icon = provider.Icon,
            RequiredPermission = provider.RequiredPermission
        };
    }

    private (DateTime FromUtc, DateTime ToUtc) ResolveWindow(GetDashboardInput input)
    {
        if (input.FromUtc.HasValue && input.ToUtc.HasValue)
        {
            return (input.FromUtc.Value, input.ToUtc.Value);
        }

        var to = Clock.Now.ToUniversalTime();
        var days = input.Range switch
        {
            DashboardDateRange.Today => 0,
            DashboardDateRange.Last7Days => 7,
            DashboardDateRange.Last30Days => 30,
            DashboardDateRange.Last90Days => 90,
            _ => 30
        };

        var zone = ResolveDashboardTimeZone();
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(to, DateTimeKind.Utc), zone);
        var localFrom = days == 0 ? localNow.Date : localNow.AddDays(-days);
        var from = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localFrom, DateTimeKind.Unspecified), zone);
        return (from, to);
    }

    private TimeZoneInfo ResolveDashboardTimeZone()
    {
        try
        {
            var configured = SettingProvider.GetOrNullAsync(SufiChain.SufiPlatform.Settings.TimingSettingNames.TimeZone)
                .GetAwaiter()
                .GetResult();
            if (!string.IsNullOrWhiteSpace(configured)
                && !string.Equals(configured, "Unspecified", StringComparison.OrdinalIgnoreCase))
            {
                return TimeZoneInfo.FindSystemTimeZoneById(configured);
            }
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException or InvalidOperationException)
        {
            // Fall through to Tehran, the platform default clock.
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        }
    }

    private string BuildCacheKey(DateTime fromUtc, DateTime toUtc, IReadOnlyList<string> visibleModules)
    {
        var tenant = CurrentTenant.Id?.ToString("N") ?? "host";
        var user = CurrentUser.Id?.ToString("N") ?? "anonymous";
        var grants = string.Join("|", visibleModules);
        return $"{tenant}:{user}:dashboard:{DashboardStatsCacheKey.Hour(fromUtc)}:{DashboardStatsCacheKey.Hour(toUtc)}:{grants}:{CultureInfo.CurrentCulture.Name}";
    }

    private async Task<int> GetCacheMinutesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var raw = await SettingProvider.GetOrNullAsync(DashboardSettings.CacheMinutes);
        cancellationToken.ThrowIfCancellationRequested();
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minutes)
            && minutes is > 0 and <= 1440)
        {
            return minutes;
        }

        return 5;
    }
}
