using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.Calendar.Events;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>Calendar stats: events in window, breakdown by status.</summary>
public class CalendarModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "Calendar";
    public override string DisplayNameKey => "Module:Calendar";
    public override string Icon => "calendar";
    public override string RequiredPermission => "SufiCalendar.Events";
    public override int Order => 50;

    private readonly ICalendarEventAppService _eventApp;

    public CalendarModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, ICalendarEventAppService eventApp)
        : base(permissionChecker, featureChecker)
    {
        _eventApp = eventApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var total = await TryAsync(cancellationToken, () => _eventApp.GetListAsync(new GetEventListInput { MaxResultCount = 1 }));
        if (total != null)
        {
            dto.Metrics.Add(Metric("TotalEvents", "Metric:Calendar:TotalEvents", total.TotalCount));
        }

        var inWindow = await TryAsync(cancellationToken, () => _eventApp.GetListAsync(new GetEventListInput
        {
            MaxResultCount = 1,
            FromUtc = fromUtc,
            ToUtc = toUtc
        }));
        if (inWindow != null)
        {
            dto.Metrics.Add(Metric("EventsInWindow", "Metric:Calendar:EventsInWindow", inWindow.TotalCount));
        }

        var page = await TryAsync(cancellationToken, () => _eventApp.GetListAsync(new GetEventListInput
        {
            MaxResultCount = 100,
            FromUtc = fromUtc,
            ToUtc = toUtc
        }));
        if (page != null)
        {
            var byStatus = page.Items
                .GroupBy(e => e.Status.ToString())
                .Select(g => EnumSlice("Metric:Calendar:Status", g.Key, g.Count()))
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
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalEvents", "Metric:Calendar:TotalEvents", "count", "none", "How many calendar events exist?");
        yield return CatalogMetric("EventsInWindow", "Metric:Calendar:EventsInWindow", "count", "daily", "How many events fall in the selected window?");
    }
}
