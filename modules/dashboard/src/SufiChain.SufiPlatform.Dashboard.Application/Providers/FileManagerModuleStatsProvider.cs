using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.FileManager.FileItems;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>File Manager stats: counts by type, total size, storage quota.</summary>
public class FileManagerModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "FileManager";
    public override string DisplayNameKey => "Module:FileManager";
    public override string Icon => "file";
    public override string RequiredPermission => "SufiFileManager.FileItems";
    public override string? RequiredFeature => "SufiFileManager.Enable";
    public override int Order => 20;

    private readonly IFileItemAppService _fileItemApp;

    public FileManagerModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IFileItemAppService fileItemApp)
        : base(permissionChecker, featureChecker)
    {
        _fileItemApp = fileItemApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var stats = await TryAsync(cancellationToken, () => _fileItemApp.GetStatisticsAsync());
        var quota = await TryAsync(cancellationToken, () => _fileItemApp.GetStorageQuotaAsync());

        if (stats != null)
        {
            dto.Metrics.Add(Metric("TotalFiles", "Metric:FileManager:TotalFiles", stats.TotalCount));
            dto.Metrics.Add(Metric("Images", "Metric:FileManager:Images", stats.ImageCount));
            dto.Metrics.Add(Metric("Videos", "Metric:FileManager:Videos", stats.VideoCount));
            dto.Metrics.Add(Metric("Documents", "Metric:FileManager:Documents", stats.DocumentCount));
            dto.Metrics.Add(Metric("Audio", "Metric:FileManager:Audio", stats.AudioCount));
            dto.Metrics.Add(Metric("TotalSize", "Metric:FileManager:TotalSize", stats.TotalSize, "N0"));

            dto.Breakdowns.Add(new BreakdownDto
            {
                Key = "ByType",
                LabelKey = "Metric:Breakdown",
                Slices =
                {
                    NamedSlice("Metric:FileManager:Images", "Images", stats.ImageCount),
                    NamedSlice("Metric:FileManager:Videos", "Videos", stats.VideoCount),
                    NamedSlice("Metric:FileManager:Documents", "Documents", stats.DocumentCount),
                    NamedSlice("Metric:FileManager:Audio", "Audio", stats.AudioCount),
                    NamedSlice("Metric:FileManager:Other", "Other", stats.OtherCount)
                }
            });
        }

        if (quota != null)
        {
            dto.Metrics.Add(Metric("QuotaUsedPct", "Metric:FileManager:QuotaUsedPct", quota.PercentageUsed, "0.0", "donut"));
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalFiles", "Metric:FileManager:TotalFiles", "count", "none", "How many files are stored?");
        yield return CatalogMetric("Images", "Metric:FileManager:Images", "count", "none", "How many images are stored?");
        yield return CatalogMetric("Videos", "Metric:FileManager:Videos", "count", "none", "How many videos are stored?");
        yield return CatalogMetric("Documents", "Metric:FileManager:Documents", "count", "none", "How many documents are stored?");
        yield return CatalogMetric("TotalSize", "Metric:FileManager:TotalSize", "amount", "none", "What is the total storage used?");
        yield return CatalogMetric("QuotaUsedPct", "Metric:FileManager:QuotaUsedPct", "ratio", "none", "What percentage of storage quota is used?");
    }
}
