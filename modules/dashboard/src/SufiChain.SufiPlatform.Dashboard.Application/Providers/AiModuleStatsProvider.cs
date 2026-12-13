using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>AI module stats: tenant-wide usage across workspaces.</summary>
public class AiModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "AI";
    public override string DisplayNameKey => "Module:AI";
    public override string Icon => "bot";
    public override string RequiredPermission => "SufiAI.AI.ViewUsage";
    public override string? RequiredFeature => "SufiAI.Enable";
    public override int Order => 10;

    private readonly IWorkspaceAppService _workspaceApp;
    private readonly IAIAppService _aiApp;

    public AiModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IWorkspaceAppService workspaceApp, IAIAppService aiApp)
        : base(permissionChecker, featureChecker)
    {
        _workspaceApp = workspaceApp;
        _aiApp = aiApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var workspaces = await TryAsync(cancellationToken, () => _workspaceApp.GetLookupAsync());
        if (workspaces == null)
        {
            return dto;
        }

        double totalRequests = 0, totalTokens = 0, totalCost = 0, successful = 0, failed = 0;

        foreach (var ws in workspaces)
        {
            var stats = await TryAsync(cancellationToken, () => _aiApp.GetUsageStatisticsAsync(ws.Id, fromUtc, toUtc));
            if (stats == null)
            {
                continue;
            }
            totalRequests += stats.TotalRequests;
            totalTokens += stats.TotalTokens;
            totalCost += (double)stats.TotalCost;
            successful += stats.SuccessfulRequests;
            failed += stats.FailedRequests;
        }

        dto.Metrics.Add(Metric("TotalRequests", "Metric:AI:TotalRequests", totalRequests));
        dto.Metrics.Add(Metric("TotalTokens", "Metric:AI:TotalTokens", totalTokens, "N0"));
        dto.Metrics.Add(Metric("TotalCost", "Metric:AI:TotalCost", totalCost, "C2"));
        dto.Metrics.Add(Metric("SuccessfulRequests", "Metric:AI:SuccessfulRequests", successful));
        dto.Metrics.Add(Metric("FailedRequests", "Metric:AI:FailedRequests", failed));

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalRequests", "Metric:AI:TotalRequests", "count", "daily", "How many AI requests were made?");
        yield return CatalogMetric("TotalTokens", "Metric:AI:TotalTokens", "count", "daily", "How many tokens were consumed?");
        yield return CatalogMetric("TotalCost", "Metric:AI:TotalCost", "amount", "daily", "What was the AI cost?");
        yield return CatalogMetric("SuccessfulRequests", "Metric:AI:SuccessfulRequests", "count", "daily", "How many AI requests succeeded?");
        yield return CatalogMetric("FailedRequests", "Metric:AI:FailedRequests", "count", "daily", "How many AI requests failed?");
    }
}
