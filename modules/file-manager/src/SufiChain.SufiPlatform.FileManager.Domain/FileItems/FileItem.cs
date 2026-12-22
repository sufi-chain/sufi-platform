using System;
using System.Collections.Generic;
using System.IO;
using SufiChain.SufiPlatform.FileManager.Storage;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.FileManager.FileItems;

/// <summary>
/// Represents a file (image, video, document, etc.)
/// </summary>
public class FileItem : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    /// <summary>
    /// Tenant ID for multi-tenancy support
    /// </summary>
    public Guid? TenantId { get; protected set; }
    
    /// <summary>
    /// Generated filename (e.g., "guid.jpg")
    /// </summary>
    public string Name { get; protected set; } = default!;
    
    /// <summary>
    /// Original filename from user
    /// </summary>
    public string OriginalName { get; protected set; } = default!;
    
    /// <summary>
    /// Full storage path in blob container
    /// </summary>
    public string BlobName { get; protected set; } = default!;
    
    /// <summary>
    /// MIME type (e.g., "image/jpeg", "video/mp4")
    /// </summary>
    public string MimeType { get; protected set; } = default!;
    
    /// <summary>
    /// File size in bytes
    /// </summary>
    public long Size { get; protected set; }

    /// <summary>
    /// Actual storage provider used when the blob was written.
    /// Null identifies legacy rows that still resolve through structure/default configuration.
    /// </summary>
    public FileStructureStorageProvider? StorageProvider { get; private set; }
    
    /// <summary>
    /// Type of file content
    /// </summary>
    public FileType FileType { get; protected set; }
    
    /// <summary>
    /// Image/Video width in pixels
    /// </summary>
    public int? Width { get; protected set; }
    
    /// <summary>
    /// Image/Video height in pixels
    /// </summary>
    public int? Height { get; protected set; }
    
    /// <summary>
    /// Video duration
    /// </summary>
    public TimeSpan? Duration { get; protected set; }
    
    /// <summary>
    /// Thumbnail blob name if generated
    /// </summary>
    public string? ThumbnailBlobName { get; protected set; }

    /// <summary>
    /// Byte size of the generated thumbnail. Counted toward the storage quota.
    /// </summary>
    public long ThumbnailByteSize { get; protected set; }
    
    /// <summary>
    /// Associated entity type (e.g., "GoodGroup", "Store", "Article")
    /// </summary>
    public string? EntityType { get; protected set; }
    
    /// <summary>
    /// Associated entity ID
    /// </summary>
    public Guid? EntityId { get; protected set; }
    
    /// <summary>
    /// Alternative text for accessibility
    /// </summary>
    public string? Alt { get; protected set; }
    
    /// <summary>
    /// Tags for categorization and search
    /// </summary>
    public List<string> Tags { get; protected set; } = new();
    
    /// <summary>
    /// Whether file has been processed (thumbnails, conversions, etc.)
    /// </summary>
    public bool IsProcessed { get; protected set; }
    
    /// <summary>
    /// Whether file is temporary (not confirmed yet)
    /// </summary>
    public bool IsTemp { get; protected set; }
    
    /// <summary>
    /// File structure key reference (e.g., "Product.MainImage")
    /// </summary>
    public string? StructureKey { get; protected set; }
    
    /// <summary>
    /// Hash of file content for duplicate detection
    /// </summary>
    public string? ContentHash { get; protected set; }

    /// <summary>
    /// Reference to custom folder (null = in structure path)
    /// </summary>
    public Guid? FolderId { get; protected set; }

    /// <summary>
    /// Whether file is archived
    /// </summary>
    public bool IsArchived { get; protected set; }
    
    /// <summary>
    /// Archive timestamp
    /// </summary>
    public DateTime? ArchivedAt { get; protected set; }
    
    /// <summary>
    /// Source entity ID (e.g., chat message ID, vision request ID)
    /// </summary>
    public Guid? SourceEntityId { get; protected set; }
    
    /// <summary>
    /// Custom metadata as serialized JSON
    /// </summary>
    public string? CustomMetadata { get; protected set; }

    protected FileItem()
    {
    }

    public FileItem(
        Guid id,
        Guid? tenantId,
        string name,
        string originalName,
        string blobName,
        string mimeType,
        long size,
        FileType fileType,
        string? structureKey = null) : base(id)
    {
        TenantId = tenantId;
        Name = name;
        OriginalName = originalName;
        BlobName = blobName;
        MimeType = mimeType;
        Size = size;
        FileType = fileType;
        StructureKey = structureKey;
        IsProcessed = false;
        IsTemp = true;
        IsArchived = false;
    }

    public void SetDimensions(int width, int height)
    {
        Width = width;
        Height = height;
    }

    public void SetDuration(TimeSpan duration)
    {
        Duration = duration;
    }

    public void SetThumbnail(string thumbnailBlobName)
    {
        ThumbnailBlobName = thumbnailBlobName;
    }

    public void SetStorageProvider(FileStructureStorageProvider storageProvider)
    {
        StorageProvider = storageProvider;
    }

    public void MarkAsProcessed()
    {
        IsProcessed = true;
    }

    public void Confirm(Guid? entityId = null)
    {
        IsTemp = false;
        if (entityId.HasValue)
        {
            EntityId = entityId;
        }
    }

    public void AssociateWith(string entityType, Guid entityId)
    {
        EntityType = entityType;
        EntityId = entityId;
    }

    public void UpdateMetadata(string? alt = null, List<string>? tags = null)
    {
        if (alt != null)
        {
            Alt = alt;
        }
        if (tags != null)
        {
            Tags = tags;
        }
    }
    
    public void Archive(string? reason = null, DateTime? archivedAt = null)
    {
        IsArchived = true;
        ArchivedAt = archivedAt ?? DateTime.UtcNow;
    }
    
    public void RestoreFromArchive()
    {
        IsArchived = false;
        ArchivedAt = null;
    }
    
    public void SetSourceEntity(Guid? sourceEntityId)
    {
        SourceEntityId = sourceEntityId;
    }

    public void SetCustomMetadata(string? metadata)
    {
        CustomMetadata = metadata;
    }

    public void Rename(string name)
    {
        Name = name;
    }

    public void SetOriginalName(string originalName)
    {
        OriginalName = originalName;
    }

    public void SetBlobName(string blobName)
    {
        BlobName = blobName;
    }

    public void SetMimeType(string mimeType)
    {
        MimeType = mimeType;
    }

    public void SetSize(long size)
    {
        Size = size;
    }

    public void SetProcessed(bool isProcessed)
    {
        IsProcessed = isProcessed;
    }

    public void ClearThumbnail()
    {
        ThumbnailBlobName = null;
        ThumbnailByteSize = 0;
    }

    public void SetThumbnailSize(long thumbnailByteSize)
    {
        ThumbnailByteSize = thumbnailByteSize;
    }

    public void ReplaceContent(string? fileName, string? mimeType, long size)
    {
        Size = size;
        if (!string.IsNullOrEmpty(fileName))
        {
            OriginalName = fileName;
            Name = Path.GetFileNameWithoutExtension(fileName);
        }

        if (!string.IsNullOrEmpty(mimeType))
        {
            MimeType = mimeType;
        }
    }

    public void ApplyConvertedFormat(string mimeType, string blobName, string originalName, long size)
    {
        MimeType = mimeType;
        BlobName = blobName;
        OriginalName = originalName;
        Size = size;
    }

    public void PlaceInFolder(Guid? folderId)
    {
        FolderId = folderId;
    }

    public void MoveToStructure(string? structureKey)
    {
        StructureKey = structureKey;
    }

    public void ApplyUploadContext(string? entityType, Guid? entityId, bool autoConfirm, string? alt, Guid? folderId)
    {
        EntityType = entityType;
        EntityId = entityId;
        IsTemp = !autoConfirm;
        if (alt != null)
        {
            Alt = alt;
        }

        FolderId = folderId;
    }

    public void CopyPlacementFrom(FileItem source, Guid? folderId, string? thumbnailBlobName)
    {
        FolderId = folderId;
        if (source.Width.HasValue && source.Height.HasValue)
        {
            SetDimensions(source.Width.Value, source.Height.Value);
        }

        if (source.Duration.HasValue)
        {
            SetDuration(source.Duration.Value);
        }

        if (!string.IsNullOrEmpty(thumbnailBlobName))
        {
            SetThumbnail(thumbnailBlobName);
        }

        UpdateMetadata(source.Alt, new List<string>(source.Tags));
        IsProcessed = source.IsProcessed;
        IsTemp = false;
    }
}
