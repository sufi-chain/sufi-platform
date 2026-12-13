using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>Chat AI usage stats: reserved/recorded/denied counts and token totals in window.</summary>
public class ChatAiUsageModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "SufiComChat";
    public override string DisplayNameKey => "Module:SufiComChat";
    public override string Icon => "message-circle";
    public override string RequiredPermission => "Chat.AiUsage.View";
    public override string? RequiredFeature => "Chat.Ai.Enable";
    public override int Order => 82;

    private readonly IChatAiUsageAppService _chatAiApp;

    public ChatAiUsageModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IChatAiUsageAppService chatAiApp)
        : base(permissionChecker, featureChecker)
    {
        _chatAiApp = chatAiApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var dash = await TryAsync(cancellationToken, () => _chatAiApp.GetDashboardAsync(new GetChatAiUsageDashboardInput
        {
            StartTime = fromUtc,
            EndTime = toUtc
        }));
        if (dash == null)
        {
            return dto;
        }

        dto.Metrics.Add(Metric("Reserved", "Metric:SufiComChat:Reserved", dash.ReservedCount));
        dto.Metrics.Add(Metric("Recorded", "Metric:SufiComChat:Recorded", dash.RecordedCount));
        dto.Metrics.Add(Metric("Denied", "Metric:SufiComChat:Denied", dash.DeniedCount));
        dto.Metrics.Add(Metric("TotalTokens", "Metric:SufiComChat:TotalTokens", dash.TotalTokens, "N0"));
        dto.Metrics.Add(Metric("PromptTokens", "Metric:SufiComChat:PromptTokens", dash.TotalPromptTokens, "N0"));
        dto.Metrics.Add(Metric("CompletionTokens", "Metric:SufiComChat:CompletionTokens", dash.TotalCompletionTokens, "N0"));

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("Reserved", "Metric:SufiComChat:Reserved", "count", "daily", "How many AI reservations were made?");
        yield return CatalogMetric("Recorded", "Metric:SufiComChat:Recorded", "count", "daily", "How many AI usages were recorded?");
        yield return CatalogMetric("Denied", "Metric:SufiComChat:Denied", "count", "daily", "How many AI usages were denied?");
        yield return CatalogMetric("TotalTokens", "Metric:SufiComChat:TotalTokens", "count", "daily", "How many chat AI tokens were consumed?");
    }
}
