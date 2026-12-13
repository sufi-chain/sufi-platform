using Volo.Abp.Caching;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Cached dashboard payload. The cache key is tenant, user, granted modules, date range, and culture.
/// </summary>
[CacheName("SufiDashboard.Stats")]
[Serializable]
public class DashboardStatsCacheItem
{
    public DashboardStatsDto Stats { get; set; } = new();
}
