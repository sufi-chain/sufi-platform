using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>CMS stats: analytics views/clicks/scrolls and top pages in window.</summary>
public class CmsModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "CMS";
    public override string DisplayNameKey => "Module:CMS";
    public override string Icon => "chart-line";
    public override string RequiredPermission => "SufiCMS.Analytics";
    public override string? RequiredFeature => "SufiCMS.Enable";
    public override int Order => 70;

    private readonly IAnalyticsAppService _analyticsApp;

    public CmsModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IAnalyticsAppService analyticsApp)
        : base(permissionChecker, featureChecker)
    {
        _analyticsApp = analyticsApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var dash = await TryAsync(cancellationToken, () => _analyticsApp.GetDashboardAsync(new GetAnalyticsDashboardInput
        {
            From = fromUtc,
            To = toUtc,
            MaxResultCount = 1
        }));
        if (dash == null)
        {
            return dto;
        }

        dto.Metrics.Add(Metric("TotalViews", "Metric:CMS:TotalViews", dash.TotalViews));
        dto.Metrics.Add(Metric("TotalClicks", "Metric:CMS:TotalClicks", dash.TotalClicks));
        dto.Metrics.Add(Metric("TotalScrolls", "Metric:CMS:TotalScrolls", dash.TotalScrolls));

        var series = new DailySeriesDto { Key = "Metric:CMS:TotalViews" };
        foreach (var point in dash.Timeline ?? new())
        {
            series.Points.Add(new DailyPointDto { Date = point.PeriodStart, Value = point.Views });
        }
        if (series.Points.Count > 0)
        {
            dto.DailySeries.Add(series);
        }

        foreach (var page in (dash.TopPages ?? new()).Take(10))
        {
            dto.TopItems.Add(new TopItemDto
            {
                Key = page.Route,
                Label = page.Route,
                Value = page.Views
            });
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalViews", "Metric:CMS:TotalViews", "count", "daily", "How many page views occurred?");
        yield return CatalogMetric("TotalClicks", "Metric:CMS:TotalClicks", "count", "daily", "How many clicks occurred?");
        yield return CatalogMetric("TotalScrolls", "Metric:CMS:TotalScrolls", "count", "daily", "How many scroll events occurred?");
    }
}
