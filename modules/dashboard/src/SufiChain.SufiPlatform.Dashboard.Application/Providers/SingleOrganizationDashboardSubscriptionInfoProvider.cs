using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>
/// Open-source default for <see cref="IDashboardSubscriptionInfoProvider"/>.
/// Reports a single organization and no tenant requests, which hides the SaaS tile.
/// Replace this registration from a commercial host with
/// <c>[Dependency(ReplaceServices = true)]</c>.
/// </summary>
public class SingleOrganizationDashboardSubscriptionInfoProvider
    : IDashboardSubscriptionInfoProvider, ITransientDependency
{
    public Task<DashboardSubscriptionInfo> GetAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new DashboardSubscriptionInfo
        {
            IsSingleOrganization = true,
            TotalTenantRequests = 0,
            StatusCounts = new List<DashboardTenantRequestStatusCount>()
        });
    }
}
