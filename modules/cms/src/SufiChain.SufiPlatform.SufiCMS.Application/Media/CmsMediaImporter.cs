using SufiChain.SufiPlatform.FileManager;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

/// <summary>
/// Stores confirmed media in the <c>cms-media</c> structure. Callers must have checked the user's
/// confirmation and permissions; folder paths outside the structure fall back to Uploads.
/// </summary>
public class CmsMediaImporter : ITransientDependency
{
    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/gif", "image/webp", "image/avif", "image/svg+xml", "image/x-icon", "image/vnd.microsoft.icon"
    };

    protected IFileStorageTrustedService FileStorage { get; }
    protected CmsMediaFolderService FolderService { get; }

    public CmsMediaImporter(IFileStorageTrustedService fileStorage, CmsMediaFolderService folderService)
    {
        FileStorage = fileStorage;
        FolderService = folderService;
    }

    public virtual async Task<FileReferenceDto> ImportBytesAsync(byte[] content, string fileName, string mimeType, string? folderPath, string? alt)
    {
        if (!AllowedMimeTypes.Contains(mimeType) || content.Length == 0 || content.LongLength > CMSConsts.MaxMediaFileSizeBytes)
        {
            throw new BusinessException(CMSErrorCodes.MediaFileNotAllowed).WithData("fileName", fileName);
        }

        return await FileStorage.UploadAsync(new FileUploadRequest
        {
            FileName = fileName,
            Content = content,
            MimeType = mimeType,
            StructureKey = CMSConsts.MediaStructureKey,
            FolderPath = await ResolveFolderAsync(folderPath),
            EntityType = CMSConsts.MediaEntityType,
            AutoConfirm = true,
            Alt = alt
        });
    }

    /// <summary>Copies a chat attachment (or any file the caller may read) into CMS media.</summary>
    public virtual async Task<FileReferenceDto> PromoteAsync(Guid sourceFileId, string? folderPath, string? alt)
    {
        var source = await FileStorage.GetContentAsync(sourceFileId);
        return await ImportBytesAsync(source.Content, source.FileName, source.MimeType, folderPath, alt);
    }

    /// <summary>Downloads a public image URL. Only http(s) to public addresses is allowed.</summary>
    public virtual async Task<FileReferenceDto> DownloadAsync(string url, string? folderPath, string? alt, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new BusinessException(CMSErrorCodes.ImportPackageInvalid).WithData("url", url);
        }

        using var response = await CmsPublicHttp.Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        var mimeType = response.Content.Headers.ContentType?.MediaType ?? GuessMimeType(uri.AbsolutePath);
        if (response.Content.Headers.ContentLength > CMSConsts.MaxMediaFileSizeBytes)
        {
            throw new BusinessException(CMSErrorCodes.ImportPackageInvalid).WithData("url", url);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > CMSConsts.MaxMediaFileSizeBytes)
            {
                throw new BusinessException(CMSErrorCodes.ImportPackageInvalid).WithData("url", url);
            }
        }

        var fileName = Path.GetFileName(uri.AbsolutePath);
        if (string.IsNullOrWhiteSpace(fileName) || !fileName.Contains('.'))
        {
            fileName = "image" + ExtensionFor(mimeType);
        }

        return await ImportBytesAsync(buffer.ToArray(), fileName, mimeType, folderPath, alt);
    }

    public virtual async Task<string> ResolveFolderAsync(string? folderPath)
    {
        var root = "/" + CMSConsts.MediaStructureKey;
        if (string.IsNullOrWhiteSpace(folderPath)
            || folderPath.Contains("..", StringComparison.Ordinal)
            || !(folderPath.Equals(root, StringComparison.OrdinalIgnoreCase) || folderPath.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase)))
        {
            return await FolderService.GetUploadsFolderAsync();
        }

        if (folderPath.Equals(CMSConsts.MediaUploadsFolder, StringComparison.OrdinalIgnoreCase))
        {
            return await FolderService.GetUploadsFolderAsync();
        }

        if (folderPath.Equals(CMSConsts.MediaGeneratedFolder, StringComparison.OrdinalIgnoreCase))
        {
            return await FolderService.GetGeneratedFolderAsync();
        }

        if (folderPath.StartsWith(CMSConsts.MediaPagesFolder + "/", StringComparison.OrdinalIgnoreCase))
        {
            return await FolderService.GetPageFolderAsync(folderPath[(CMSConsts.MediaPagesFolder.Length + 1)..]);
        }

        return folderPath.TrimEnd('/');
    }

    private static string GuessMimeType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".avif" => "image/avif",
        ".svg" => "image/svg+xml",
        ".ico" => "image/x-icon",
        _ => "application/octet-stream"
    };

    private static string ExtensionFor(string mimeType) => mimeType.ToLowerInvariant() switch
    {
        "image/jpeg" => ".jpg",
        "image/gif" => ".gif",
        "image/webp" => ".webp",
        "image/avif" => ".avif",
        "image/svg+xml" => ".svg",
        _ => ".png"
    };
}
