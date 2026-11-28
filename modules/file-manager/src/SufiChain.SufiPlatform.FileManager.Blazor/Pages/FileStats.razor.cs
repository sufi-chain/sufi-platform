using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.FileManager.Blazor.Public.Services;
using SufiChain.SufiPlatform.FileManager.Permissions;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.FileManager.Localization;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.Application.Dtos;
using Microsoft.AspNetCore.Authorization;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Pages;

public partial class FileStats : FileManagerComponentBase
{
    [Inject] private IFileItemAppService FileItemAppService { get; set; } = default!;
    [Inject] private IFileStructureAppService FileStructureAppService { get; set; } = default!;
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected IFileItemUrlProvider FileItemUrlProvider { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private List<FileItemDto> _recentFiles = new();
    private bool _viewerModalOpen;
    private FileItemDto? _viewingItem;
   private List<FileStructureDto> _structures = new();
   private FileStatistics _statistics = new();
    private StorageQuotaDto? _quota;
    private bool _canDelete;
    private bool _statsReady;
    private bool _statsFailed;
    private bool _statsLoaded;
    private bool _structuresReady;
    private bool _structuresFailed;
    private bool _structuresLoaded;
    private bool _recentReady;
    private bool _recentFailed;
    private bool _recentLoaded;

    protected override void OnInitialized()
    {
        SetupPageLayout();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await LoadData();
        }
    }

    private void SetupPageLayout()
    {
        PageLayout.Title = L["Menu:FileStats"];
        // Breadcrumbs are auto-generated from menu hierarchy by the layout
    }

   private async Task LoadData()
   {
        _canDelete = await AuthorizationService.IsGrantedAsync(FileManagerPermissions.FileItems.Delete);
       await Task.WhenAll(
           LoadRecentFiles(),
           LoadStructures(),
           RefreshStats()
       );

        StateHasChanged(); // Update UI with results
    }

    private async Task LoadRecentFiles()
    {
        _recentFailed = false;
        if (!_recentLoaded)
        {
            _recentReady = false;
        }

        try
        {
            var result = await FileItemAppService.GetListAsync(new GetFileListInput
            {
                Sorting = "CreationTime DESC",
                MaxResultCount = 10
            });
            _recentFiles = result.Items.ToList();
            _recentLoaded = true;
            _recentFailed = false;
        }
        catch (Exception exception)
        {
            _recentFailed = true;
            if (!_recentLoaded)
            {
                _recentFiles = new();
            }

            Logger.LogWarning(exception, "Recent files could not be loaded.");
        }
        finally
        {
            _recentReady = true;
        }
    }

    private async Task LoadStructures()
    {
        _structuresFailed = false;
        if (!_structuresLoaded)
        {
            _structuresReady = false;
        }

        try
        {
            var result = await FileStructureAppService.GetListAsync(new PagedAndSortedResultRequestDto());
            _structures = result.Items.ToList();
            _structuresLoaded = true;
            _structuresFailed = false;
        }
        catch (Exception exception)
        {
            _structuresFailed = true;
            if (!_structuresLoaded)
            {
                _structures = new();
            }

            Logger.LogWarning(exception, "File structures could not be loaded.");
        }
        finally
        {
            _structuresReady = true;
        }
    }

    private async Task RefreshStats()
    {
        _statsFailed = false;
        if (!_statsLoaded)
        {
            _statsReady = false;
        }

        try
        {
            var stats = await FileItemAppService.GetStatisticsAsync();
            _statistics.TotalCount = (int)stats.TotalCount;
            _statistics.ImageCount = (int)stats.ImageCount;
            _statistics.VideoCount = (int)stats.VideoCount;
            _statistics.DocumentCount = (int)stats.DocumentCount;
            _statistics.AudioCount = (int)stats.AudioCount;
            _statistics.TotalSize = stats.TotalSize;
            _statsLoaded = true;
            try
            {
                _quota = await FileItemAppService.GetStorageQuotaAsync();
            }
            catch (Exception quotaException)
            {
                _quota = null;
                Logger.LogDebug(quotaException, "Storage quota could not be loaded.");
            }
            _statsFailed = false;
        }
        catch (Exception exception)
        {
            _statsFailed = true;
            Logger.LogWarning(exception, "File statistics could not be loaded.");
        }
        finally
        {
            _statsReady = true;
        }
    }

    private void ViewFile(FileItemDto item)
    {
        _viewingItem = item;
        _viewerModalOpen = true;
    }

    private void DownloadFile(FileItemDto item)
    {
        var url = FileItemUrlProvider.GetDownloadUrl(item.Id, item.StructureBaseUrl, item.StructureIsPublicAccess, item.BlobName, item.TenantId, item.StructureStorageProvider);
        NavigationManager.NavigateTo(url, forceLoad: true);
    }

    private async Task DeleteFile(Guid id)
    {
        try
        {
            await FileItemAppService.DeleteAsync(id);
            await Notify.SuccessAsync(L["FileDeletedSuccessfully"]);
            await LoadData();
        }
        catch (Exception ex)
        {
            await NotifyOperationFailedAsync(ex, "FailedToDelete");
        }
    }

    private static string GetViewerMediaKey(FileItemDto item)
    {
        var ticks = (item.LastModificationTime ?? item.CreationTime).Ticks;
        return $"{item.Id}_{ticks}";
    }

    private string GetDownloadUrl(FileItemDto file)
    {
        return FileItemUrlProvider.GetDownloadUrl(file.Id, file.StructureBaseUrl, file.StructureIsPublicAccess, file.BlobName, file.TenantId, file.StructureStorageProvider);
    }

    private string GetThumbnailUrl(FileItemDto file)
    {
        return FileItemUrlProvider.GetThumbnailUrl(file.Id, (file.LastModificationTime ?? file.CreationTime).Ticks, file.StructureBaseUrl, file.StructureIsPublicAccess, file.ThumbnailBlobName, file.TenantId, file.StructureStorageProvider);
    }

    private string GetFileIconName(FileType fileType)
    {
        return fileType switch
        {
            FileType.Image => "file",
            FileType.Video => "file",
            FileType.Document => "file",
            FileType.Audio => "file",
            _ => "file"
        };
    }

    private SbColor GetFileTypeColor(FileType fileType)
    {
        return fileType switch
        {
            FileType.Image => SbColor.Success,
            FileType.Video => SbColor.Info,
            FileType.Document => SbColor.Warning,
            FileType.Audio => SbColor.Primary,
            _ => SbColor.Default
        };
    }

    private static IEnumerable<FileType> GetFileTypes(FileType allowedTypes)
    {
        foreach (FileType type in Enum.GetValues<FileType>())
        {
            if (type != FileType.None && allowedTypes.HasFlag(type))
                yield return type;
        }
    }

    private static IEnumerable<string> GetExtensions(string? allowedExtensions)
    {
        if (string.IsNullOrWhiteSpace(allowedExtensions))
            yield break;
        foreach (var ext in allowedExtensions.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = ext.Trim();
            if (trimmed.Length > 0)
                yield return trimmed;
        }
    }

    private string FormatSize(long bytes)
    {
        if (bytes == 0) return "0 B";
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

   private bool CanDelete()
   {
        return _canDelete;
   }

    private class FileStatistics
    {
        public int TotalCount { get; set; }
        public int ImageCount { get; set; }
        public int VideoCount { get; set; }
        public int DocumentCount { get; set; }
        public int AudioCount { get; set; }
        public long TotalSize { get; set; }
    }
}
