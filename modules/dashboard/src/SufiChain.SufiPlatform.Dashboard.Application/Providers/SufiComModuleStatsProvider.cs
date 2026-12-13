using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>SufiCom notification stats: SMS/Voice/InApp delivery in window.</summary>
public class SufiComModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "SufiCom";
    public override string DisplayNameKey => "Module:SufiCom";
    public override string Icon => "mail";
    public override string RequiredPermission => "SufiCom.Admin.Notifications.View";
    public override string? RequiredFeature => "SufiCom.Enable";
    public override int Order => 80;

    private readonly INotificationComposerAppService _notificationApp;

    public SufiComModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, INotificationComposerAppService notificationApp)
        : base(permissionChecker, featureChecker)
    {
        _notificationApp = notificationApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var dash = await TryAsync(cancellationToken, () => _notificationApp.GetDashboardAsync(new NotificationDashboardInput
        {
            StartDate = fromUtc,
            EndDate = toUtc
        }));
        if (dash == null)
        {
            return dto;
        }

        dto.Metrics.Add(Metric("SmsSent", "Metric:SufiCom:SmsSent", dash.TotalSmsSent));
        dto.Metrics.Add(Metric("SmsDelivered", "Metric:SufiCom:SmsDelivered", dash.TotalSmsDelivered));
        dto.Metrics.Add(Metric("SmsFailed", "Metric:SufiCom:SmsFailed", dash.TotalSmsFailed));
        dto.Metrics.Add(Metric("VoiceSent", "Metric:SufiCom:VoiceSent", dash.TotalVoiceSent));
        dto.Metrics.Add(Metric("VoiceDelivered", "Metric:SufiCom:VoiceDelivered", dash.TotalVoiceDelivered));
        dto.Metrics.Add(Metric("InAppReceived", "Metric:SufiCom:InAppReceived", dash.TotalInAppReceived));
        dto.Metrics.Add(Metric("InAppUnread", "Metric:SufiCom:InAppUnread", dash.TotalInAppUnread));

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("SmsSent", "Metric:SufiCom:SmsSent", "count", "daily", "How many SMS were sent?");
        yield return CatalogMetric("SmsDelivered", "Metric:SufiCom:SmsDelivered", "count", "daily", "How many SMS were delivered?");
        yield return CatalogMetric("SmsFailed", "Metric:SufiCom:SmsFailed", "count", "daily", "How many SMS failed?");
        yield return CatalogMetric("VoiceSent", "Metric:SufiCom:VoiceSent", "count", "daily", "How many voice calls were sent?");
        yield return CatalogMetric("InAppReceived", "Metric:SufiCom:InAppReceived", "count", "daily", "How many in-app notifications were received?");
        yield return CatalogMetric("InAppUnread", "Metric:SufiCom:InAppUnread", "count", "none", "How many in-app notifications are unread?");
    }
}
