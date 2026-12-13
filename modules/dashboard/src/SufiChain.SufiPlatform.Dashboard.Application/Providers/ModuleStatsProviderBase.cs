using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>
/// Shared helpers for per-module stats providers. Providers wrap every module
/// AppService call in <see cref="TryAsync"/> so a single module outage or API
/// mismatch never breaks the whole dashboard.
/// Stats are computed only after the caller's permission and feature are checked.
/// </summary>
public abstract class ModuleStatsProviderBase : IModuleStatsProvider
{
    private readonly IPermissionChecker _permissionChecker;
    private readonly IFeatureChecker _featureChecker;

    protected ModuleStatsProviderBase(
        IPermissionChecker permissionChecker,
        IFeatureChecker featureChecker)
    {
        _permissionChecker = permissionChecker;
        _featureChecker = featureChecker;
    }

    public ILogger<ModuleStatsProviderBase> Logger { get; set; } =
        NullLogger<ModuleStatsProviderBase>.Instance;

    public abstract string Module { get; }
    public abstract string DisplayNameKey { get; }
    public abstract string Icon { get; }
    public abstract string RequiredPermission { get; }
    public virtual string? RequiredFeature => null;
    public virtual int Order => 100;

    public virtual async Task<ModuleStatsDto?> GetStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        if (!await CanExposeAsync())
        {
            return null;
        }

        return await CollectStatsAsync(fromUtc, toUtc, cancellationToken);
    }

    protected abstract Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    public abstract IEnumerable<StatsMetricDto> GetCatalogMetrics();

    /// <summary>Permission and feature gate used by the provider before it reads module data.</summary>
    public virtual async Task<bool> CanExposeAsync()
    {
        if (string.IsNullOrWhiteSpace(RequiredPermission)
            || !await _permissionChecker.IsGrantedAsync(RequiredPermission))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(RequiredFeature))
        {
            return true;
        }

        return await _featureChecker.IsEnabledAsync(RequiredFeature);
    }

    protected ModuleStatsDto NewModule()
    {
        return new ModuleStatsDto
        {
            Module = Module,
            DisplayNameKey = DisplayNameKey,
            Icon = Icon,
            RequiredPermission = RequiredPermission
        };
    }

    protected async Task<T?> TryAsync<T>(
        CancellationToken cancellationToken,
        Func<Task<T>> action)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var result = await action();
            cancellationToken.ThrowIfCancellationRequested();
            return result;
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
                "Dashboard metric source failed for module {DashboardModule}.",
                Module);
            return default;
        }
    }

    protected static MetricValueDto Metric(string key, string labelKey, double value, string? format = "N0", string? chartType = "line")
    {
        return new MetricValueDto
        {
            Key = key,
            LabelKey = labelKey,
            Value = value,
            Format = format,
            DisplayValue = value.ToString(format),
            ChartType = chartType
        };
    }

    protected static BreakdownSliceDto NamedSlice(string labelKey, string fallback, double value)
    {
        return new BreakdownSliceDto
        {
            LabelKey = labelKey,
            Label = fallback,
            Value = value
        };
    }

    protected static BreakdownSliceDto EnumSlice(string keyPrefix, string name, double value)
    {
        return NamedSlice($"{keyPrefix}:{name}", name, value);
    }

    protected static StatsMetricDto CatalogMetric(string key, string descriptionKey, string dataType, string dateDimension, string sampleQuery)
    {
        return new StatsMetricDto
        {
            Module = string.Empty,
            Key = key,
            DescriptionKey = descriptionKey,
            DataType = dataType,
            DateDimension = dateDimension,
            RequiredPermission = string.Empty,
            SampleQuery = sampleQuery
        };
    }
}
