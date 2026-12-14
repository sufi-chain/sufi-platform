using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Dtos;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>Identity stats: users, and security events in the selected window.</summary>
public class IdentityModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "Identity";
    public override string DisplayNameKey => "Module:Identity";
    public override string Icon => "users";
    public override string RequiredPermission => "SufiIdentity.SecurityLogs";
    public override int Order => 30;

    private readonly IIdentityUserAppService _userApp;
    private readonly IIdentitySecurityLogAppService _securityLogApp;

    public IdentityModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IIdentityUserAppService userApp, IIdentitySecurityLogAppService securityLogApp)
        : base(permissionChecker, featureChecker)
    {
        _userApp = userApp;
        _securityLogApp = securityLogApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var users = await TryAsync(cancellationToken, () => _userApp.GetListAsync(new GetIdentityUsersInput { MaxResultCount = 1 }));
        if (users != null)
        {
            dto.Metrics.Add(Metric("TotalUsers", "Metric:Identity:TotalUsers", users.TotalCount));
        }

        var events = await TryAsync(cancellationToken, () => _securityLogApp.GetListAsync(new GetSecurityLogListInput
        {
            MaxResultCount = 1,
            StartTime = fromUtc,
            EndTime = toUtc
        }));
        if (events != null)
        {
            dto.Metrics.Add(Metric("SecurityEvents", "Metric:Identity:SecurityEvents", events.TotalCount));
        }

        var failures = await TryAsync(cancellationToken, () => _securityLogApp.GetListAsync(new GetSecurityLogListInput
        {
            MaxResultCount = 1,
            StartTime = fromUtc,
            EndTime = toUtc,
            Action = "LoginFailed"
        }));
        if (failures != null)
        {
            dto.Metrics.Add(Metric("FailedLogins", "Metric:Identity:FailedLogins", failures.TotalCount));
        }

        var successes = await TryAsync(cancellationToken, () => _securityLogApp.GetListAsync(new GetSecurityLogListInput
        {
            MaxResultCount = 1,
            StartTime = fromUtc,
            EndTime = toUtc,
            Action = "LoginSucceeded"
        }));
        if (successes != null)
        {
            dto.Metrics.Add(Metric("SuccessfulLogins", "Metric:Identity:SuccessfulLogins", successes.TotalCount));
        }

        dto.DetailsUrl = SecurityLogListWindow.ToPath(fromUtc, toUtc);
        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalUsers", "Metric:Identity:TotalUsers", "count", "none", "How many users are registered?");
        yield return CatalogMetric("SecurityEvents", "Metric:Identity:SecurityEvents", "count", "daily", "How many security events occurred?");
        yield return CatalogMetric("FailedLogins", "Metric:Identity:FailedLogins", "count", "daily", "How many failed logins occurred?");
        yield return CatalogMetric("SuccessfulLogins", "Metric:Identity:SuccessfulLogins", "count", "daily", "How many successful logins occurred?");
    }
}
