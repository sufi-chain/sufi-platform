using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Date range presets understood by the dashboard.
/// </summary>
public enum DashboardDateRange
{
    Today = 0,
    Last7Days = 7,
    Last30Days = 30,
    Last90Days = 90
}

/// <summary>
/// Input for <see cref="IDashboardAppService.GetAsync"/>.
/// </summary>
public class GetDashboardInput
{
    public DashboardDateRange Range { get; set; } = DashboardDateRange.Last30Days;

    /// <summary>Optional explicit window. When set, overrides <see cref="Range"/>.</summary>
    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }
}

/// <summary>
/// The full dashboard payload: one entry per module the caller is authorized to see.
/// </summary>
public class DashboardStatsDto
{
    public DateTime FromUtc { get; set; }

    public DateTime ToUtc { get; set; }

    public DateTime GeneratedAtUtc { get; set; }

    public List<ModuleStatsDto> Modules { get; set; } = new();
}

/// <summary>
/// Stats for a single module on the dashboard.
/// </summary>
public class ModuleStatsDto
{
    /// <summary>Stable module key (e.g. "AI", "FileManager").</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>Localized module display name key (e.g. "Module:AI").</summary>
    public string DisplayNameKey { get; set; } = string.Empty;

    /// <summary>Icon name from <c>SufiIcons.Generated.cs</c>.</summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>Permission required to view this module's stats.</summary>
    public string RequiredPermission { get; set; } = string.Empty;

    /// <summary>Headline KPI metrics for the selected window.</summary>
    public List<MetricValueDto> Metrics { get; set; } = new();

    /// <summary>Daily time series for the selected window.</summary>
    public List<DailySeriesDto> DailySeries { get; set; } = new();

    /// <summary>Categorical breakdowns (e.g. by status, type, channel).</summary>
    public List<BreakdownDto> Breakdowns { get; set; } = new();

    /// <summary>Top items by volume for the selected window.</summary>
    public List<TopItemDto> TopItems { get; set; } = new();

    /// <summary>Optional page that lists the same window these metrics used.</summary>
    public string? DetailsUrl { get; set; }
}

public class MetricValueDto
{
    /// <summary>Stable metric key (e.g. "TotalRequests").</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Localized label key (e.g. "Metric:AI:TotalRequests").</summary>
    public string LabelKey { get; set; } = string.Empty;

    public double Value { get; set; }

    public string? DisplayValue { get; set; }

    /// <summary>Optional format string (e.g. "N0", "C2").</summary>
    public string? Format { get; set; }

    /// <summary>Optional delta vs the previous equivalent window (percentage points).</summary>
    public double? TrendPercent { get; set; }

    /// <summary>Optional trend direction: -1, 0, 1.</summary>
    public int? TrendDirection { get; set; }

    /// <summary>Suggested chart type for this metric's daily series.</summary>
    public string? ChartType { get; set; }
}

public class DailySeriesDto
{
    /// <summary>Metric key this series belongs to.</summary>
    public string Key { get; set; } = string.Empty;

    public List<DailyPointDto> Points { get; set; } = new();
}

public class DailyPointDto
{
    public DateTime Date { get; set; }

    public double Value { get; set; }
}

public class BreakdownDto
{
    public string Key { get; set; } = string.Empty;

    public string LabelKey { get; set; } = string.Empty;

    public List<BreakdownSliceDto> Slices { get; set; } = new();
}

public class BreakdownSliceDto
{
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Localization key for <see cref="Label"/>. The dashboard shows the
    /// translated text when this key exists, and <see cref="Label"/> otherwise.
    /// </summary>
    public string? LabelKey { get; set; }

    public double Value { get; set; }

    public string? Color { get; set; }
}

public class TopItemDto
{
    public string Key { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public double Value { get; set; }

    public string? Url { get; set; }
}
