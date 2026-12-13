using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>Forms stats: total forms and breakdown by publish state.</summary>
public class FormsModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "Forms";
    public override string DisplayNameKey => "Module:Forms";
    public override string Icon => "file";
    public override string RequiredPermission => "SufiForms.Records";
    public override string? RequiredFeature => "SufiForms.Enable";
    public override int Order => 100;

    private readonly IFormDefinitionAppService _formApp;

    public FormsModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IFormDefinitionAppService formApp)
        : base(permissionChecker, featureChecker)
    {
        _formApp = formApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var total = await TryAsync(cancellationToken, () => _formApp.GetListAsync(new GetFormDefinitionsInput { MaxResultCount = 1 }));
        if (total != null)
        {
            dto.Metrics.Add(Metric("TotalForms", "Metric:Forms:TotalForms", total.TotalCount));
        }

        var page = await TryAsync(cancellationToken, () => _formApp.GetListAsync(new GetFormDefinitionsInput { MaxResultCount = 200 }));
        if (page != null)
        {
            var byState = page.Items
                .GroupBy(f => f.PublishState.ToString())
                .Select(g => EnumSlice("Metric:Forms:PublishState", g.Key, g.Count()))
                .ToList();
            if (byState.Count > 0)
            {
                dto.Breakdowns.Add(new BreakdownDto
                {
                    Key = "ByPublishState",
                    LabelKey = "Metric:Breakdown",
                    Slices = byState
                });
            }
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalForms", "Metric:Forms:TotalForms", "count", "none", "How many forms exist?");
    }
}
