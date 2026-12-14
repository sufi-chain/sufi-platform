using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.FileManager.Blazor.Public.Services;
using SufiChain.SufiPlatform.FileManager.Localization;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Public.Components;

/// <summary>
/// A download button/link for files.
/// </summary>
public partial class FileDownloadLink : ComponentBase
{
    [Inject]
    protected IFilePublicUrlResolver UrlResolver { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiFileManagerResource> L { get; set; } = default!;

    /// <summary>
    /// The file ID to provide download for.
    /// </summary>
    [Parameter]
    public Guid FileId { get; set; }

    /// <summary>
    /// When set, the link uses this URL and skips the file-manager permission lookup.
    /// </summary>
    [Parameter]
    public string? DirectUrl { get; set; }

    /// <summary>
    /// Whether to render as a button style (default) or link style.
    /// </summary>
    [Parameter]
    public bool AsButton { get; set; } = true;

    /// <summary>
    /// Whether to show the file icon.
    /// </summary>
    [Parameter]
    public bool ShowIcon { get; set; } = true;

    /// <summary>
    /// Whether to show the file size.
    /// </summary>
    [Parameter]
    public bool ShowSize { get; set; } = true;

    /// <summary>
    /// Custom text to display. If not set, uses the file name.
    /// </summary>
    [Parameter]
    public string? Text { get; set; }

    /// <summary>
    /// Size in bytes when <see cref="DirectUrl"/> skips the file lookup.
    /// Chat attachments stay private, so the link cannot ask the public file API for this.
    /// </summary>
    [Parameter]
    public long? KnownSize { get; set; }

    /// <summary>
    /// CSS class for the link/button.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Child content to customize the link content.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Template to show while loading.
    /// </summary>
    [Parameter]
    public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>
    /// Template to show on error.
    /// </summary>
    [Parameter]
    public RenderFragment? ErrorTemplate { get; set; }

    private FilePublicInfo? _fileInfo;
    private bool _isLoading = true;
    private bool _hasError;
    private Guid _lastFileId;

    protected override async Task OnParametersSetAsync()
    {
        if (!string.IsNullOrWhiteSpace(DirectUrl))
        {
            _fileInfo = new FilePublicInfo
            {
                FileName = string.IsNullOrWhiteSpace(Text) ? "file" : Text,
                DownloadUrl = DirectUrl,
                Size = KnownSize ?? 0
            };
            _isLoading = false;
            _hasError = false;
            return;
        }

        if (FileId != _lastFileId && FileId != Guid.Empty)
        {
            _lastFileId = FileId;
            await LoadFileInfoAsync();
        }
    }

    private async Task LoadFileInfoAsync()
    {
        _isLoading = true;
        _hasError = false;
        StateHasChanged();

        try
        {
            _fileInfo = await UrlResolver.GetFilePublicInfoAsync(FileId);
            if (_fileInfo == null || string.IsNullOrEmpty(_fileInfo.DownloadUrl))
            {
                _hasError = true;
            }
        }
        catch
        {
            _hasError = true;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private string GetFileIcon()
    {
        if (_fileInfo == null)
        {
            return "file";
        }

        return _fileInfo.MimeType.ToLowerInvariant() switch
        {
            var m when m.StartsWith("image/") => "file-image",
            var m when m.StartsWith("video/") => "file-video",
            var m when m.StartsWith("audio/") => "file-audio",
            var m when m.Contains("pdf") => "file-pdf",
            var m when m.Contains("word") || m.Contains("msword") || m.Contains("opendocument.text") => "file-doc",
            var m when m.Contains("excel") || m.Contains("spreadsheet") || m.Contains("opendocument.spreadsheet") => "file-excel",
            var m when m.Contains("powerpoint") || m.Contains("presentation") || m.Contains("opendocument.presentation") => "file-ppt",
            var m when m.Contains("csv") => "file-csv",
            var m when m.Contains("json") => "file-json",
            var m when m.Contains("xml") => "file-xml",
            var m when m.Contains("zip") || m.Contains("rar") || m.Contains("archive") || m.Contains("x-7z") => "file-archive",
            var m when m.Contains("text") => "file-text",
            _ => "file"
        };
    }

    private static string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        var order = 0;
        double size = bytes;

        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }

        return $"{size:0.##} {sizes[order]}";
    }
}
