# File Manager Configuration

The File Manager module has a meaningful configuration surface across storage, processing, validation, and quotas.

## 1. FileManagerOptions

Configure these options in the host module:

| Option | Default | Purpose |
| --- | --- | --- |
| `BaseUrl` | unset | Host base used for Quick Share links. The HTTP API module copies `App:SelfUrl` when this is empty. Download, thumbnail, and stream links stay on the current host and ignore an absolute `BaseUrl` |
| `DefaultStorageQuotaMB` | `0` | Per-tenant storage quota in MB when `SufiFileManager.StorageQuota` is `0` and this option is greater than `0`. `0` leaves the setting value in place |
| `MaxInMemoryFileSizeMB` | `10` | Upload buffering threshold. Larger files are buffered to disk |
| `MaxUploadFileSizeMB` | `500` | Hard upload size cap in MB. Also used as the tenant policy maximum when `SufiFileManager.MaxFileSize` is missing or not positive |
| `DefaultWebPQuality` | `80` | Default WebP quality |
| `DefaultMaxImageWidth` / `DefaultMaxImageHeight` | `4096` | Default maximum image dimensions |
| `EnableWebPConversionByDefault` | `true` | Default WebP conversion |
| `ResizeLargeImagesByDefault` | `true` | Default large-image resize |
| `SeedDefaultStructures` | `true` | Seeds the default `General` structure |
| `FolderAdminRoleName` | `admin` | Role that grants folder administration inside the current tenant |
| `FileAccessTokenSecret` | unset | Secret for signed thumbnail and stream tokens |
| `FileAccessTokenValidityMinutes` | `60` | Token lifetime |

`DefineStructure` starts a structure builder. `AddDefaultStructures` adds the permissive `General` structure when it is missing.

## 2. Blob storage

`SufiFileManagerEntityFrameworkCoreModule` configures `FileManagerContainer` to use the database blob provider. The host can override that with another `Configure<AbpBlobStoringOptions>` call, for example file system, MinIO, or S3.

Database blobs live on `SufiBlobDatabaseDbContext`. Map them with `builder.ConfigureSufiBlobDatabase()`. File Manager tables live on `FileManagerDbContext` and are mapped with `builder.ConfigureSufiFileManager()`.

Runtime provider selection uses setting `SufiFileManager.Storage.DefaultProvider` plus the Database, FileSystem, MinIO, and S3 keys listed in [Settings](settings.md). The File Manager connection string name is `SufiFileManager`.

## 3. Tiered applications (Blazor and API on different URLs)

When Blazor and the API run on different origins, set the File Manager remote base URL in the Blazor app:

```json
{
  "RemoteServices": {
    "SufiFileManager": { "BaseUrl": "https://localhost:44305/" }
  }
}
```

`FileItemUrlProvider` reads `RemoteServices:SufiFileManager:BaseUrl`, then `RemoteServices:FileManager:BaseUrl`, then `RemoteServices:Default:BaseUrl`. `FileManagerOptions.BaseUrl` is bound from the `FileManager` configuration section.

## 4. Permissions

File Manager permissions are listed in [Permissions](permissions.md). Administrative pages and settings groups use those names.

## Key settings defined in source

| Setting | Default | Purpose |
| --- | --- | --- |
| `SufiFileManager.StorageQuota` | `1024` | Per-tenant storage quota in MB |
| `SufiFileManager.MaxFileSize` | `104857600` | Maximum file size in bytes |
| `SufiFileManager.AllowedImageExtensions` | `jpg,jpeg,png,gif,webp,svg` | Allowed image file extensions |
| `SufiFileManager.AllowedVideoExtensions` | `mp4,webm,ogg,mov,avi` | Allowed video file extensions |
| `SufiFileManager.AllowedDocumentExtensions` | `pdf,doc,docx,xls,xlsx,ppt,pptx,txt` | Allowed document file extensions |
| `SufiFileManager.EnableWebPConversion` | `true` | Enables WebP conversion |
| `SufiFileManager.WebPQuality` | `80` | WebP quality level |
| `SufiFileManager.ThumbnailWidth` | `200` | Default thumbnail width |
| `SufiFileManager.ThumbnailHeight` | `200` | Default thumbnail height |
| `SufiFileManager.MaxImageWidth` | `4096` | Maximum image width |
| `SufiFileManager.MaxImageHeight` | `4096` | Maximum image height |
| `SufiFileManager.AutoDeleteTempMediaAfterDays` | `7` | Temporary-media cleanup retention |
| `SufiFileManager.EnableDuplicateDetection` | `true` | Duplicate detection toggle |

## Additional configuration areas

- file structures and validation rules
- blob storage provider selection
- public versus private asset access behavior
- rich text integration behavior
- server/WASM access-token and URL resolution behavior

## Related guidance

- [Integration Guide](integration-guide.md)
- [Settings](settings.md)
- [Permissions](permissions.md)
- [Image Editor](image-editor-guide.md)
