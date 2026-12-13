using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>Tags stats: total tags, breakdown by scope.</summary>
public class TagsModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "Tags";
    public override string DisplayNameKey => "Module:Tags";
    public override string Icon => "tag";
    public override string RequiredPermission => "SufiTags.Tags";
    public override string? RequiredFeature => "SufiTags.Enable";
    public override int Order => 60;

    private readonly ITagAppService _tagApp;

    public TagsModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, ITagAppService tagApp)
        : base(permissionChecker, featureChecker)
    {
        _tagApp = tagApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var total = await TryAsync(cancellationToken, () => _tagApp.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 1 }));
        if (total != null)
        {
            dto.Metrics.Add(Metric("TotalTags", "Metric:Tags:TotalTags", total.TotalCount));
        }

        var page = await TryAsync(cancellationToken, () => _tagApp.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 200 }));
        if (page != null)
        {
            var byScope = page.Items
                .GroupBy(t => t.Scope ?? "Default")
                // sufi-chain#414: localized scope names (Metric:Tags:Scope:<scope>); unknown scopes keep their key.
                .Select(g => EnumSlice("Metric:Tags:Scope", g.Key, g.Count()))
                .ToList();
            if (byScope.Count > 0)
            {
                dto.Breakdowns.Add(new BreakdownDto
                {
                    Key = "ByScope",
                    LabelKey = "Metric:Breakdown",
                    Slices = byScope
                });
            }
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalTags", "Metric:Tags:TotalTags", "count", "none", "How many tags exist?");
    }
}
