using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Pluggable per-module stats provider. Each module contributes one
/// implementation that gathers authorized activity stats for the dashboard.
/// The provider itself refuses to compute or return data unless the caller
/// has <see cref="RequiredPermission"/> and, when set, <see cref="RequiredFeature"/>.
/// </summary>
public interface IModuleStatsProvider
{
    /// <summary>Stable module key (e.g. "AI", "FileManager").</summary>
    string Module { get; }

    /// <summary>Localization key for the module display name (e.g. "Module:AI").</summary>
    string DisplayNameKey { get; }

    /// <summary>SufiIcon name (must exist in SufiIcons.Generated.cs).</summary>
    string Icon { get; }

    /// <summary>Permission a user needs to see this module's stats.</summary>
    string RequiredPermission { get; }

    /// <summary>
    /// Feature that must be enabled for this module's stats.
    /// Null when the module has no feature flag.
    /// </summary>
    string? RequiredFeature { get; }

    /// <summary>Tile sort order.</summary>
    int Order { get; }

    /// <summary>
    /// Gathers stats for the selected UTC window.
    /// Returns null when the caller lacks the permission or feature.
    /// </summary>
    Task<ModuleStatsDto?> GetStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>Declares the BI metrics this module exposes for the Hooshvare catalog.</summary>
    IEnumerable<StatsMetricDto> GetCatalogMetrics();
}
