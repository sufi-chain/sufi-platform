using System;

using System.Collections.Generic;

using System.Linq;

using System.Threading;

using System.Threading.Tasks;

using SufiChain.SufiPlatform.Application.Dtos;

using SufiChain.SufiPlatform.Dashboard.Dashboard;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Volo.Abp.Authorization.Permissions;

using Volo.Abp.Features;



namespace SufiChain.SufiPlatform.Dashboard.Providers;



/// <summary>AI Hooshvares stats: total hooshvares, enabled vs disabled, breakdown by kind.</summary>

public class AiHooshvaresModuleStatsProvider : ModuleStatsProviderBase

{

    public override string Module => "AIHooshvare";

    public override string DisplayNameKey => "Module:AIHooshvare";

    public override string Icon => "bot";

    public override string RequiredPermission => "SufiAI.Hooshvare.ViewRuns";

    public override string? RequiredFeature => "SufiAI.Hooshvare.Enable";

    public override int Order => 140;



    private readonly IHooshvareDefinitionAppService _hooshvareApp;



    public AiHooshvaresModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IHooshvareDefinitionAppService hooshvareApp)

        : base(permissionChecker, featureChecker)

    {

        _hooshvareApp = hooshvareApp;

    }



    protected override async Task<ModuleStatsDto> CollectStatsAsync(

        DateTime fromUtc,

        DateTime toUtc,

        CancellationToken cancellationToken = default)

    {

        var dto = NewModule();



        var total = await TryAsync(cancellationToken, () => _hooshvareApp.GetListAsync(new GetHooshvareDefinitionsInput { MaxResultCount = 1 }));

        if (total != null)

        {

            dto.Metrics.Add(Metric("TotalHooshvares", "Metric:AIHooshvare:TotalHooshvares", total.TotalCount));

        }



        var page = await TryAsync(cancellationToken, () => _hooshvareApp.GetListAsync(new GetHooshvareDefinitionsInput { MaxResultCount = 200 }));

        if (page != null)

        {

            dto.Metrics.Add(Metric("EnabledHooshvares", "Metric:AIHooshvare:EnabledHooshvares", page.Items.Count(c => c.IsEnabled)));



            var byKind = page.Items

                .GroupBy(c => c.Kind.ToString())

                .Select(g => EnumSlice("Metric:AIHooshvare:Kind", g.Key, g.Count()))

                .ToList();

            if (byKind.Count > 0)

            {

                dto.Breakdowns.Add(new BreakdownDto

                {

                    Key = "ByKind",

                    LabelKey = "Metric:Breakdown",

                    Slices = byKind

                });

            }

        }



        return dto;

    }



    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()

    {

        yield return CatalogMetric("TotalHooshvares", "Metric:AIHooshvare:TotalHooshvares", "count", "none", "How many AI hooshvares exist?");

        yield return CatalogMetric("EnabledHooshvares", "Metric:AIHooshvare:EnabledHooshvares", "count", "none", "How many AI hooshvares are enabled?");

    }

}

