# SufiChain.SufiPlatform.FileManager – API Reference

## Application Services

### IFileItemAppService

Main service for file item operations.

**Namespace:** `SufiChain.SufiPlatform.FileManager.FileItems`

#### UploadAsync

Upload a single file (small files; loads into memory).

```csharp
Task<FileItemDto> UploadAsync(UploadFileInput input)
```

**Parameters:**
- `FileName` (string) – Original file name
- `Content` (byte[]) – File content
- `MimeType` (string) – MIME type
- `StructureKey` (string?) – File structure key for validation
- `EntityType` (string?) – Associated entity type
- `EntityId` (Guid?) – Associated entity ID
- `FolderId` (Guid?) – Target folder when `FolderPath` is not set
- `FolderPath` (string?) – Target folder path. Takes precedence over `FolderId`. Empty uploads to root
- `AutoConfirm` (bool) – Auto-confirm or upload as temp
- `Alt` (string?) – Alt text for images. Public access is determined by the structure's **IsPublicAccess**, not per-file

**Returns:** `FileItemDto`

---

#### UploadStreamAsync

Upload a file using streaming (memory-efficient for large files).

```csharp
Task<FileItemDto> UploadStreamAsync(UploadFileStreamInput input)
```

**Parameters:**
- `FileName`, `ContentStream`, `ContentLength`, `MimeType`, `StructureKey`, `EntityType`, `EntityId`, `AutoConfirm`, `Alt`, `SkipProcessing`

---

#### UploadMultipleAsync

Upload multiple files.

```csharp
Task<ListResultDto<FileItemDto>> UploadMultipleAsync(UploadMultipleFileInput input)
```

---

#### GetAsync

Get a file item by ID.

```csharp
Task<FileItemDto> GetAsync(Guid id)
```

---

#### GetListAsync

Get a list of file items with filtering and paging.

```csharp
Task<PagedResultDto<FileItemDto>> GetListAsync(GetFileListInput input)
```

**Parameters:**
- `Keyword` (string?) – Search in file names
- `FileType` (FileType?) – Filter by type (Image, Video, Document, Audio)
- `EntityType` (string?) – Filter by entity type
- `EntityId` (Guid?) – Filter by entity ID
- `StructureKey` (string?) – Filter by structure
- `OnlyFromPublicStructures` (bool?) – Filter to files from structures with IsPublicAccess = true
- `IsTemp` (bool?) – Filter by temp status
- `Sorting` (string?) – e.g. `"CreationTime DESC"`
- `SkipCount`, `MaxResultCount` – Pagination

---

#### DeleteAsync / DeleteManyAsync

```csharp
Task DeleteAsync(Guid id)
Task DeleteManyAsync(Guid[] ids)
```

---

#### UpdateMetadataAsync

Update file metadata (alt text, name, tags).

```csharp
Task<FileItemDto> UpdateMetadataAsync(Guid id, UpdateFileMetadataInput input)
```

---

#### GetDownloadUrlAsync / GetThumbnailUrlAsync

```csharp
Task<string> GetDownloadUrlAsync(Guid id)
Task<string> GetThumbnailUrlAsync(Guid id)
```

#### Other file-item operations

```csharp
Task<string> GetTemporaryAccessUrlAsync(Guid id, int durationMinutes)
Task RevokeTemporaryAccessUrlsAsync(Guid id)
Task<FileItemDto> ReplaceContentAsync(Guid id, ReplaceFileContentInput input)
Task<FileItemDto> SaveAsAsync(Guid sourceId, SaveAsFileInput input)
Task ArchiveAsync(Guid id, string? reason = null)
Task<int> ArchiveOldFilesAsync(ArchiveOldFilesInput input)
Task RestoreFromArchiveAsync(Guid id)
Task<PagedResultDto<FileItemDto>> GetArchivedFilesAsync(GetArchivedFilesInput input)
```

---

#### GetStatisticsAsync

```csharp
Task<FileStatisticsDto> GetStatisticsAsync()
```

**Returns:**
```csharp
public class FileStatisticsDto
{
    public int TotalCount { get; set; }
    public int ImageCount { get; set; }
    public int VideoCount { get; set; }
    public int DocumentCount { get; set; }
    public int AudioCount { get; set; }
    public int OtherCount { get; set; }
    public long TotalSize { get; set; }
}
```

---

#### GetStorageQuotaAsync

```csharp
Task<StorageQuotaDto> GetStorageQuotaAsync()
```

**Returns:**
```csharp
public class StorageQuotaDto
{
    public long UsedBytes { get; set; }
    public long LimitBytes { get; set; }
    public double PercentageUsed { get; set; }
    public bool IsUnlimited { get; set; }
}
```

---

#### ConfirmAsync

Confirm a temporary file (move from temp to permanent storage).

```csharp
Task<FileItemDto> ConfirmAsync(Guid id)
```

---

### IFileStructureAppService

Service for managing file structures.

**Namespace:** `SufiChain.SufiPlatform.FileManager.FileStructures`

```csharp
Task<PagedResultDto<FileStructureDto>> GetListAsync(PagedAndSortedResultRequestDto input)
Task<FileStructureDto> GetAsync(Guid id)
Task<FileStructureDto> GetByKeyAsync(string key)
Task<List<FileStructureUploadOptionDto>> GetUploadOptionsAsync()
Task<bool> ExistsAsync(string key)
Task<FileStructureDto> CreateAsync(CreateUpdateFileStructureDto input)
Task<FileStructureDto> UpdateAsync(Guid id, CreateUpdateFileStructureDto input)
Task DeleteAsync(Guid id)
Task<FileStructureDefaultDto?> GetDefaultConfigAsync(string key)
Task<List<FileStructureDefaultDto>> GetAllDefaultConfigsAsync()
Task<FileStructureDto> ResetToDefaultAsync(Guid id)
Task<bool> IsModifiedFromDefaultAsync(Guid id)
```

---

### IFolderAppService

Service for managing folders.

**Namespace:** `SufiChain.SufiPlatform.FileManager.FileFolders`

```csharp
Task<List<FolderTreeNodeDto>> GetTreeAsync(Guid? tenantId = null)
Task<List<FolderTreeNodeDto>> GetChildrenAsync(Guid? parentId, string? parentPath = null)
Task<FolderContentsDto> GetContentsAsync(GetFolderContentsInput input)
Task<FileFolderDto> GetAsync(Guid id)
Task<FileFolderDto?> GetByPathAsync(string path)
Task<FileFolderDto?> GetOrCreateFolderByPathAsync(string path)
Task<FileFolderDto> CreateAsync(CreateFolderInput input)
Task<FileFolderDto> RenameAsync(Guid id, RenameFolderInput input)
Task DeleteAsync(Guid id, bool recursive = false)
Task<FileFolderDto> MoveAsync(Guid id, MoveFolderInput input)
Task<FileFolderDto> CopyAsync(Guid id, Guid? targetParentId)
Task SetPermissionsAsync(Guid folderId, SetFolderPermissionsInput input)
Task<List<FolderPermissionDto>> GetPermissionsAsync(Guid folderId)
Task<bool> HasPermissionAsync(Guid folderId, FolderPermissionLevelDto level)
Task ShareAsync(Guid folderId, ShareFolderInput input)
Task UnshareAsync(Guid folderId, Guid tenantId)
Task<List<FolderTreeNodeDto>> GetSharedFoldersAsync()
Task<FolderStatisticsDto> GetStatisticsAsync(Guid? folderId, string? path = null)
```

---

## DTOs

### FileItemDto

```csharp
public class FileItemDto : FullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public string Name { get; set; }
    public string OriginalName { get; set; }
    public string BlobName { get; set; }
    public string MimeType { get; set; }
    public long Size { get; set; }
    public FileStructureStorageProvider? StorageProvider { get; set; }
    public FileType FileType { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public TimeSpan? Duration { get; set; }
    public string? ThumbnailBlobName { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? Alt { get; set; }
    public List<string> Tags { get; set; }
    public bool StructureIsPublicAccess { get; set; }
    public string? StructureBaseUrl { get; set; }
    public string? StructureStorageProvider { get; set; }
    public bool IsProcessed { get; set; }
    public bool IsTemp { get; set; }
    public string? StructureKey { get; set; }
    public Guid? FolderId { get; set; }
    public bool IsArchived { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public Guid? SourceEntityId { get; set; }
    public string? SourceEntityType { get; set; }
    public Dictionary<string, string>? CustomMetadata { get; set; }
}
```

### FileStructureDto

```csharp
public class FileStructureDto : AuditedEntityDto<Guid>
{
    public string Key { get; set; }
    public string DisplayName { get; set; }
    public string? Description { get; set; }
    public string LocalizationResourceName { get; set; }
    public FileType AllowedFileTypes { get; set; }
    public string AllowedExtensions { get; set; }
    public string AllowedMimeTypes { get; set; }
    public long MaxFileSize { get; set; }
    public int? MinImageWidth { get; set; }
    public int? MinImageHeight { get; set; }
    public int? MaxImageWidth { get; set; }
    public int? MaxImageHeight { get; set; }
    public bool IsMultiple { get; set; }
    public int? MaxCount { get; set; }
    public bool IsRequired { get; set; }
    public bool GenerateThumbnail { get; set; }
    public int ThumbnailWidth { get; set; }
    public int ThumbnailHeight { get; set; }
    public bool EnableWebPConversion { get; set; }
    public int WebPQuality { get; set; }
    public bool ResizeLargeImages { get; set; }
    public string? StorageProvider { get; set; }
    public bool IsPublicAccess { get; set; }
    public string? BaseUrl { get; set; }
    public bool IsStatic { get; set; }
    public bool HasDefaultConfig { get; set; }
    public bool IsModifiedFromDefault { get; set; }
    public FileStructureStorageConfigDto? StorageConfig { get; set; }
}
```

---

## Enums

### FileType

```csharp
[Flags]
public enum FileType
{
    None = 0,
    Image = 1,
    Video = 2,
    Document = 4,
    Audio = 8
}
```

---

## HTTP API Endpoints

Controllers use these prefixes:

- `api/file-manager/file-items`
- `api/file-manager/file-structures`
- `api/file-manager/folders`
- `api/file-manager/operations`
- `api/file-manager/migrations`
- `integration-api/file-manager/files`
- `s/{token}` for Quick Share

### File Items

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/file-manager/file-items/upload` | Upload single file (multipart) |
| POST | `/api/file-manager/file-items/upload-json` | Upload single file (JSON) |
| POST | `/api/file-manager/file-items/upload-stream` | Upload single file (streaming) |
| POST | `/api/file-manager/file-items/upload-multiple` | Upload multiple files |
| POST | `/api/file-manager/file-items/upload-multiple-json` | Upload multiple files (JSON) |
| GET | `/api/file-manager/file-items/{id}` | Get file item |
| GET | `/api/file-manager/file-items` | List file items (query params for filter/page) |
| GET | `/api/file-manager/file-items/{id}/download` | Download file |
| GET | `/api/file-manager/file-items/{id}/stream` | Stream file (range requests) |
| GET | `/api/file-manager/file-items/{id}/thumbnail` | Get thumbnail |
| PUT | `/api/file-manager/file-items/{id}/content` | Replace file content |
| POST | `/api/file-manager/file-items/save-as/{sourceId}` | Save edited content as a new file |
| PUT | `/api/file-manager/file-items/{id}/metadata` | Update metadata |
| POST | `/api/file-manager/file-items/{id}/confirm` | Confirm temp file |
| DELETE | `/api/file-manager/file-items/{id}` | Delete file |
| POST | `/api/file-manager/file-items/delete-many` | Delete multiple files |
| GET | `/api/file-manager/file-items/storage-quota` | Get storage quota |
| GET | `/api/file-manager/file-items/statistics` | Get statistics |
| GET | `/api/file-manager/file-items/{id}/download-url` | Get download URL |
| GET | `/api/file-manager/file-items/{id}/thumbnail-url` | Get thumbnail URL |
| GET | `/api/file-manager/file-items/{id}/temporary-access-url` | Create a Quick Share URL |
| POST | `/api/file-manager/file-items/{id}/temporary-access-url/revoke` | Revoke Quick Share URLs |
| POST | `/api/file-manager/file-items/{id}/archive` | Archive a file |
| POST | `/api/file-manager/file-items/archive-old` | Archive files older than the given criteria |
| POST | `/api/file-manager/file-items/{id}/restore` | Restore an archived file |
| GET | `/api/file-manager/file-items/archived` | List archived files |

### File Structures

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/file-manager/file-structures/{id}` | Get structure |
| GET | `/api/file-manager/file-structures/by-key/{key}` | Get by key |
| GET | `/api/file-manager/file-structures` | List structures |
| GET | `/api/file-manager/file-structures/upload-options` | Structure choices for uploaders |
| GET | `/api/file-manager/file-structures/exists/{key}` | Check whether a structure key exists |
| GET | `/api/file-manager/file-structures/defaults/{key}` | Get the developer default for a key |
| GET | `/api/file-manager/file-structures/defaults` | List developer defaults |
| POST | `/api/file-manager/file-structures` | Create structure |
| PUT | `/api/file-manager/file-structures/{id}` | Update structure |
| DELETE | `/api/file-manager/file-structures/{id}` | Delete structure |
| POST | `/api/file-manager/file-structures/{id}/reset-to-default` | Reset a structure to its developer default |
| GET | `/api/file-manager/file-structures/{id}/is-modified` | Check whether a structure differs from its default |

### Folders

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/file-manager/folders/{id}` | Get folder |
| GET | `/api/file-manager/folders/tree` | Get folder tree |
| GET | `/api/file-manager/folders/children` | Get child folders |
| GET | `/api/file-manager/folders/contents` | Get folder contents |
| GET | `/api/file-manager/folders/by-path` | Get folder by path |
| POST | `/api/file-manager/folders/get-or-create-by-path` | Ensure a folder path exists |
| POST | `/api/file-manager/folders` | Create folder |
| PUT | `/api/file-manager/folders/{id}/rename` | Rename folder |
| DELETE | `/api/file-manager/folders/{id}` | Delete folder |
| POST | `/api/file-manager/folders/{id}/move` | Move folder |
| POST | `/api/file-manager/folders/{id}/copy` | Copy folder |
| GET | `/api/file-manager/folders/{folderId}/permissions` | Get folder permissions |
| PUT | `/api/file-manager/folders/{folderId}/permissions` | Set folder permissions |
| GET | `/api/file-manager/folders/{folderId}/has-permission` | Check a folder permission |
| POST | `/api/file-manager/folders/{folderId}/share` | Share folder with tenants |
| DELETE | `/api/file-manager/folders/{folderId}/share/{tenantId}` | Unshare folder |
| GET | `/api/file-manager/folders/shared` | List folders shared with the current tenant |
| GET | `/api/file-manager/folders/statistics` | Get folder statistics |

---

## Permissions

| Permission | Description |
|------------|-------------|
| `SufiFileManager.FileItems` | View file items |
| `SufiFileManager.FileItems.Create` | Upload |
| `SufiFileManager.FileItems.Update` | Update metadata |
| `SufiFileManager.FileItems.Delete` | Delete |
| `SufiFileManager.FileStructures` | View structures |
| `SufiFileManager.FileStructures.Create` | Create |
| `SufiFileManager.FileStructures.Update` | Update |
| `SufiFileManager.FileStructures.Delete` | Delete |
| `SufiFileManager.Settings` | Open File Manager settings |
| `SufiFileManager.StorageSettings` | Manage storage settings |
| `SufiFileManager.ArchivingSettings` | Manage archiving settings |

---

## Blazor URL Provider

For tiered apps (Blazor and API on different origins), use **IFileItemUrlProvider** from `SufiChain.SufiPlatform.FileManager.Blazor.Public.Services`:

```csharp
public interface IFileItemUrlProvider
{
    string ApiBaseUrl { get; }
    string GetThumbnailUrl(Guid fileItemId, long? cacheBust = null, string? structureBaseUrl = null, bool structureIsPublicAccess = false, string? thumbnailBlobName = null, Guid? tenantId = null, string? structureStorageProvider = null);
    string GetDownloadUrl(Guid fileItemId, string? structureBaseUrl = null, bool structureIsPublicAccess = false, string? blobName = null, Guid? tenantId = null, string? structureStorageProvider = null);
    string GetStreamUrl(Guid fileItemId, long? cacheBust = null, string? structureBaseUrl = null, bool structureIsPublicAccess = false, string? blobName = null, Guid? tenantId = null, string? structureStorageProvider = null);
}
```

`FileItemUrlProvider` reads `RemoteServices:SufiFileManager:BaseUrl`, then `RemoteServices:FileManager:BaseUrl`, then `RemoteServices:Default:BaseUrl`. When a structure uses `S3Provider` with public access and a `BaseUrl`, the provider returns a direct object-storage URL. Otherwise it builds `api/file-manager/file-items/{id}/thumbnail|download|stream` and appends a signed token unless the structure is public.

---

## See Also

- [Configuration](configuration.md)
- [Integration guide](integration-guide.md)
- [Blazor components guide](blazor-components-guide.md)
