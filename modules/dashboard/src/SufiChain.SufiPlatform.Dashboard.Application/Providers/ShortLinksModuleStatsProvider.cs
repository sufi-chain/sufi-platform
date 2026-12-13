using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.ShortLinks;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>Short Links stats: total/active links, new links in window, top links by clicks.</summary>
public class ShortLinksModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "ShortLinks";
    public override string DisplayNameKey => "Module:ShortLinks";
    public override string Icon => "link";
    public override string RequiredPermission => "SufiShortLinks.ShortLinks.ViewAnalytics";
    public override string? RequiredFeature => "SufiShortLinks.Enable";
    public override int Order => 40;

    private readonly IShortUrlAppService _shortUrlApp;

    public ShortLinksModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IShortUrlAppService shortUrlApp)
        : base(permissionChecker, featureChecker)
    {
        _shortUrlApp = shortUrlApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var total = await TryAsync(cancellationToken, () => _shortUrlApp.GetListAsync(new GetShortUrlListDto { MaxResultCount = 1 }));
        if (total != null)
        {
            dto.Metrics.Add(Metric("TotalLinks", "Metric:ShortLinks:TotalLinks", total.TotalCount));
        }

        var active = await TryAsync(cancellationToken, () => _shortUrlApp.GetListAsync(new GetShortUrlListDto { MaxResultCount = 1, IsActive = true }));
        if (active != null)
        {
            dto.Metrics.Add(Metric("ActiveLinks", "Metric:ShortLinks:ActiveLinks", active.TotalCount));
        }

        var recent = await TryAsync(cancellationToken, () => _shortUrlApp.GetListAsync(new GetShortUrlListDto
        {
            MaxResultCount = 1,
            CreatedAfter = fromUtc,
            CreatedBefore = toUtc
        }));
        if (recent != null)
        {
            dto.Metrics.Add(Metric("NewLinks", "Metric:ShortLinks:NewLinks", recent.TotalCount));
        }

        var top = await TryAsync(cancellationToken, () => _shortUrlApp.GetListAsync(new GetShortUrlListDto
        {
            MaxResultCount = 10,
            Sorting = "ClickCount desc"
        }));
        if (top != null)
        {
            double topClicks = 0;
            foreach (var item in top.Items)
            {
                topClicks += item.ClickCount;
                dto.TopItems.Add(new TopItemDto
                {
                    Key = item.Id.ToString(),
                    Label = ShortLinkLabel(item),
                    Value = item.ClickCount,
                    Url = "/panel/admin/short-links"
                });
            }
            dto.Metrics.Add(Metric("TopClicks", "Metric:ShortLinks:TopClicks", topClicks));
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalLinks", "Metric:ShortLinks:TotalLinks", "count", "none", "How many short links exist?");
        yield return CatalogMetric("ActiveLinks", "Metric:ShortLinks:ActiveLinks", "count", "none", "How many short links are active?");
        yield return CatalogMetric("NewLinks", "Metric:ShortLinks:NewLinks", "count", "daily", "How many short links were created?");
        yield return CatalogMetric("TopClicks", "Metric:ShortLinks:TopClicks", "count", "none", "How many clicks did the top links get?");
    }

    private static string ShortLinkLabel(ShortUrlDto item)
    {
        if (!string.IsNullOrWhiteSpace(item.Description))
        {
            return item.Description.Trim();
        }

        if (!string.IsNullOrWhiteSpace(item.DestinationUrl))
        {
            return item.DestinationUrl.Trim();
        }

        return item.ShortCode;
    }
}
