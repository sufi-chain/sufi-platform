using System;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace SufiChain.SufiPlatform.FileManager.FileStructures;

/// <summary>
/// Defines validation rules and processing options for file uploads.
/// Structures are host-wide: <see cref="Key"/> is unique across the catalog.
/// </summary>
public class FileStructure : AuditedAggregateRoot<Guid>
{
    /// <summary>
    /// Unique key identifier (e.g., "Product.MainImage", "Article.Gallery")
    /// </summary>
    public string Key { get; protected set; } = default!;

    /// <summary>
    /// Display name for UI
    /// </summary>
    public string DisplayName { get; protected set; } = default!;

    /// <summary>
    /// Description of the structure's purpose
    /// </summary>
    public string? Description { get; protected set; }

    /// <summary>
    /// Allowed file types (flags enum)
    /// </summary>
    public FileType AllowedFileTypes { get; protected set; }

    /// <summary>
    /// Allowed file extensions (comma-separated, e.g., "jpg,png,webp")
    /// </summary>
    public string AllowedExtensions { get; protected set; } = default!;

    /// <summary>
    /// Allowed MIME types (comma-separated)
    /// </summary>
    public string AllowedMimeTypes { get; protected set; } = default!;

    /// <summary>
    /// Maximum file size in bytes
    /// </summary>
    public long MaxFileSize { get; protected set; }

    /// <summary>
    /// Minimum image width in pixels
    /// </summary>
    public int? MinImageWidth { get; protected set; }

    /// <summary>
    /// Minimum image height in pixels
    /// </summary>
    public int? MinImageHeight { get; protected set; }

    /// <summary>
    /// Maximum image width in pixels
    /// </summary>
    public int? MaxImageWidth { get; protected set; }

    /// <summary>
    /// Maximum image height in pixels
    /// </summary>
    public int? MaxImageHeight { get; protected set; }

    /// <summary>
    /// Whether multiple files are allowed
    /// </summary>
    public bool IsMultiple { get; protected set; }

    /// <summary>
    /// Maximum number of files (if IsMultiple is true)
    /// </summary>
    public int? MaxCount { get; protected set; }

    /// <summary>
    /// Whether at least one file is required
    /// </summary>
    public bool IsRequired { get; protected set; }

    /// <summary>
    /// Whether to generate thumbnails
    /// </summary>
    public bool GenerateThumbnail { get; protected set; }

    /// <summary>
    /// Thumbnail width in pixels
    /// </summary>
    public int ThumbnailWidth { get; protected set; } = 200;

    /// <summary>
    /// Thumbnail height in pixels
    /// </summary>
    public int ThumbnailHeight { get; protected set; } = 200;

    /// <summary>
    /// Whether to convert images to WebP format
    /// </summary>
    public bool EnableWebPConversion { get; protected set; }

    /// <summary>
    /// WebP quality (1-100)
    /// </summary>
    public int WebPQuality { get; protected set; } = 80;

    /// <summary>
    /// Storage provider name (null for default)
    /// </summary>
    public string? StorageProvider { get; protected set; }

    /// <summary>
    /// Whether files should be publicly accessible.
    /// For S3 storage, uploads use public-read ACL and links use BaseUrl (or derived S3 URL) directly.
    /// </summary>
    public bool IsPublicAccess { get; protected set; }

    /// <summary>
    /// Public object-storage or CDN base URL for file links when IsPublicAccess is true (S3).
    /// When null with public S3, derived from endpoint/bucket/region. Otherwise falls back to API base URLs.
    /// </summary>
    public string? BaseUrl { get; protected set; }

    /// <summary>
    /// Whether to resize large images automatically
    /// </summary>
    public bool ResizeLargeImages { get; protected set; }

    protected FileStructure()
    {
    }

    public FileStructure(
        Guid id,
        string key,
        string displayName,
        FileType allowedFileTypes,
        string allowedExtensions,
        string allowedMimeTypes,
        long maxFileSize) : base(id)
    {
        SetKey(key);
        SetDisplayName(displayName);
        SetAllowedTypes(allowedFileTypes, allowedExtensions, allowedMimeTypes);
        SetMaxFileSize(maxFileSize);
    }

    public void SetKey(string key)
    {
        Key = Check.NotNullOrWhiteSpace(key, nameof(key), 256);
    }

    public void SetDisplayName(string displayName)
    {
        DisplayName = Check.NotNullOrWhiteSpace(displayName, nameof(displayName), 256);
    }

    public void SetDescription(string? description)
    {
        Description = Check.Length(description, nameof(description), 1024);
    }

    public void SetAllowedTypes(FileType allowedFileTypes, string allowedExtensions, string allowedMimeTypes)
    {
        AllowedFileTypes = allowedFileTypes;
        AllowedExtensions = Check.NotNullOrWhiteSpace(allowedExtensions, nameof(allowedExtensions), 512);
        AllowedMimeTypes = Check.NotNullOrWhiteSpace(allowedMimeTypes, nameof(allowedMimeTypes), 1024);
    }

    public void SetMaxFileSize(long maxFileSize)
    {
        if (maxFileSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxFileSize));
        }

        MaxFileSize = maxFileSize;
    }

    public void SetImageConstraints(
        int? minWidth = null,
        int? minHeight = null,
        int? maxWidth = null,
        int? maxHeight = null)
    {
        MinImageWidth = minWidth;
        MinImageHeight = minHeight;
        MaxImageWidth = maxWidth;
        MaxImageHeight = maxHeight;
    }

    public void ConfigureThumbnail(bool generate, int width = 200, int height = 200)
    {
        GenerateThumbnail = generate;
        ThumbnailWidth = width;
        ThumbnailHeight = height;
    }

    public void ConfigureWebPConversion(bool enable, int quality = 80)
    {
        EnableWebPConversion = enable;
        WebPQuality = Math.Clamp(quality, 1, 100);
    }

    public void SetMultipleFilesConfig(bool isMultiple, int? maxCount = null)
    {
        IsMultiple = isMultiple;
        MaxCount = maxCount;
    }

    public void SetRequired(bool isRequired)
    {
        IsRequired = isRequired;
    }

    public void SetStorage(string? storageProvider, bool isPublicAccess, string? baseUrl)
    {
        StorageProvider = Check.Length(storageProvider, nameof(storageProvider), 128);
        IsPublicAccess = isPublicAccess;
        BaseUrl = Check.Length(baseUrl, nameof(baseUrl), 512);
    }

    public void SetPublicAccess(bool isPublicAccess)
    {
        IsPublicAccess = isPublicAccess;
    }

    public void SetResizeLargeImages(bool resizeLargeImages)
    {
        ResizeLargeImages = resizeLargeImages;
    }

    public void Apply(
        string key,
        string displayName,
        string? description,
        FileType allowedFileTypes,
        string allowedExtensions,
        string allowedMimeTypes,
        long maxFileSize,
        int? minImageWidth,
        int? minImageHeight,
        int? maxImageWidth,
        int? maxImageHeight,
        bool isMultiple,
        int? maxCount,
        bool isRequired,
        bool generateThumbnail,
        int thumbnailWidth,
        int thumbnailHeight,
        bool enableWebPConversion,
        int webPQuality,
        bool resizeLargeImages,
        string? storageProvider,
        bool isPublicAccess,
        string? baseUrl)
    {
        SetKey(key);
        SetDisplayName(displayName);
        SetDescription(description);
        SetAllowedTypes(allowedFileTypes, allowedExtensions, allowedMimeTypes);
        SetMaxFileSize(maxFileSize);
        SetImageConstraints(minImageWidth, minImageHeight, maxImageWidth, maxImageHeight);
        SetMultipleFilesConfig(isMultiple, maxCount);
        SetRequired(isRequired);
        ConfigureThumbnail(generateThumbnail, thumbnailWidth, thumbnailHeight);
        ConfigureWebPConversion(enableWebPConversion, webPQuality);
        SetResizeLargeImages(resizeLargeImages);
        SetStorage(storageProvider, isPublicAccess, baseUrl);
    }
}
