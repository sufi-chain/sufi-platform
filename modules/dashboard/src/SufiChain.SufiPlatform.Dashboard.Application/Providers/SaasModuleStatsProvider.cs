using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.Dashboard.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>
/// SaaS tile: tenant-request total and status breakdown.
/// Hidden when <see cref="IDashboardSubscriptionInfoProvider"/> reports a single organization.
/// </summary>
public class SaasModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "SaaS";
    public override string DisplayNameKey => "Module:SaaS";
    public override string Icon => "grid";
    public override string RequiredPermission => DashboardPermissions.Dashboard.View;
    public override int Order => 130;

    private readonly IDashboardSubscriptionInfoProvider _subscriptions;

    public SaasModuleStatsProvider(
        IPermissionChecker permissionChecker,
        IFeatureChecker featureChecker,
        IDashboardSubscriptionInfoProvider subscriptions)
        : base(permissionChecker, featureChecker)
    {
        _subscriptions = subscriptions;
    }

    public override async Task<ModuleStatsDto?> GetStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var info = await TryAsync(cancellationToken, () => _subscriptions.GetAsync(cancellationToken));
        if (info == null || info.IsSingleOrganization)
        {
            return null;
        }

        if (!await CanExposeAsync())
        {
            return null;
        }

        return Build(info);
    }

    protected override Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Build(new DashboardSubscriptionInfo()));
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalTenantRequests", "Metric:SaaS:TotalTenantRequests", "count", "none", "How many tenant requests exist?");
    }

    private ModuleStatsDto Build(DashboardSubscriptionInfo info)
    {
        var dto = NewModule();
        dto.Metrics.Add(Metric("TotalTenantRequests", "Metric:SaaS:TotalTenantRequests", info.TotalTenantRequests));

        var byStatus = info.StatusCounts
            .Where(item => !string.IsNullOrWhiteSpace(item.Status))
            .Select(item => EnumSlice("Metric:SaaS:Status", item.Status, item.Count))
            .ToList();
        if (byStatus.Count > 0)
        {
            dto.Breakdowns.Add(new BreakdownDto
            {
                Key = "ByStatus",
                LabelKey = "Metric:Breakdown",
                Slices = byStatus
            });
        }

        return dto;
    }
}
