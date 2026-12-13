using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Supplies the dashboard SaaS tile with subscription and tenant-request totals.
/// Open-source hosts register <c>SingleOrganizationDashboardSubscriptionInfoProvider</c>,
/// which reports one organization and no tenant requests.
/// A commercial or Enterprise host replaces this service with
/// <c>[Dependency(ReplaceServices = true)]</c>.
/// </summary>
public interface IDashboardSubscriptionInfoProvider
{
    /// <summary>
    /// Returns the current subscription snapshot.
    /// The dashboard calls this once per stats refresh.
    /// </summary>
    Task<DashboardSubscriptionInfo> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Snapshot consumed by <c>SaasModuleStatsProvider</c>.
/// <see cref="IsSingleOrganization"/> hides the SaaS tile on open-source hosts.
/// </summary>
public class DashboardSubscriptionInfo
{
    /// <summary>
    /// True for the open-source single-organization host. False when a commercial
    /// provider is reporting tenant-request activity.
    /// </summary>
    public bool IsSingleOrganization { get; set; }

    /// <summary>Total tenant requests. Zero on the open-source host.</summary>
    public long TotalTenantRequests { get; set; }

    /// <summary>
    /// Counts grouped by status name. The dashboard localizes each status as
    /// <c>Metric:SaaS:Status:{Status}</c>.
    /// </summary>
    public IReadOnlyList<DashboardTenantRequestStatusCount> StatusCounts { get; set; }
        = new List<DashboardTenantRequestStatusCount>();
}

/// <summary>One status bucket in <see cref="DashboardSubscriptionInfo.StatusCounts"/>.</summary>
public class DashboardTenantRequestStatusCount
{
    public string Status { get; set; } = string.Empty;

    public int Count { get; set; }
}
