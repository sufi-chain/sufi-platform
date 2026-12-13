using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>CRM contacts stats: total contacts, onboarded, and pending invitations.</summary>
public class CrmModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "CRM";
    public override string DisplayNameKey => "Module:CRM";
    public override string Icon => "users";
    public override string RequiredPermission => "SufiCRM.Contacts";
    public override string? RequiredFeature => "SufiCRM.Enable";
    public override int Order => 110;

    private readonly IContactAppService _contactApp;

    public CrmModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IContactAppService contactApp)
        : base(permissionChecker, featureChecker)
    {
        _contactApp = contactApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var total = await TryAsync(cancellationToken, () => _contactApp.GetListAsync(new GetContactsInput { MaxResultCount = 1 }));
        if (total != null)
        {
            dto.Metrics.Add(Metric("TotalContacts", "Metric:CRM:TotalContacts", total.TotalCount));
        }

        var onboarded = await TryAsync(cancellationToken, () => _contactApp.GetListAsync(new GetContactsInput { MaxResultCount = 1, IsOnboarded = true }));
        if (onboarded != null)
        {
            dto.Metrics.Add(Metric("Onboarded", "Metric:CRM:Onboarded", onboarded.TotalCount));
        }

        var invited = await TryAsync(cancellationToken, () => _contactApp.GetListAsync(new GetContactsInput { MaxResultCount = 1, HasInvitation = true }));
        if (invited != null)
        {
            dto.Metrics.Add(Metric("PendingInvitations", "Metric:CRM:PendingInvitations", invited.TotalCount));
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalContacts", "Metric:CRM:TotalContacts", "count", "none", "How many contacts exist?");
        yield return CatalogMetric("Onboarded", "Metric:CRM:Onboarded", "count", "none", "How many contacts completed onboarding?");
        yield return CatalogMetric("PendingInvitations", "Metric:CRM:PendingInvitations", "count", "none", "How many contacts have pending invitations?");
    }
}
