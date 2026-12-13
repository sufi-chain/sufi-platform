using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Aggregates authorized per-module activity stats for the main panel dashboard.
/// Each module is gated by its own permission; unauthorized modules are omitted.
/// Results are cached in the distributed cache with a short TTL.
/// </summary>
public interface IDashboardAppService
{
    /// <summary>Gets the dashboard payload for the current user/tenant and selected window.</summary>
    Task<DashboardStatsDto> GetAsync(
        GetDashboardInput input,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the BI Hooshvare stats catalog: the full list of metrics available
    /// across modules, filtered to those the caller is authorized to read.
    /// </summary>
    Task<StatsCatalogDto> GetStatsCatalogAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Catalog entry describing a single BI metric for Hooshvare consumption.
/// </summary>
public class StatsCatalogDto
{
    public DateTime GeneratedAtUtc { get; set; }

    public List<StatsMetricDto> Metrics { get; set; } = new();
}

public class StatsMetricDto
{
    /// <summary>Stable module key (e.g. "AI").</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>Stable metric key (e.g. "TotalRequests").</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Localized description key.</summary>
    public string DescriptionKey { get; set; } = string.Empty;

    /// <summary>Data type: "count", "amount", "ratio", "duration".</summary>
    public string DataType { get; set; } = string.Empty;

    /// <summary>Date dimension: "daily", "none".</summary>
    public string DateDimension { get; set; } = string.Empty;

    /// <summary>Permission a caller needs to read this metric.</summary>
    public string RequiredPermission { get; set; } = string.Empty;

    /// <summary>Natural-language sample query a Hooshvare could answer with this metric.</summary>
    public string SampleQuery { get; set; } = string.Empty;
}
