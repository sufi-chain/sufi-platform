# File Manager Settings

The File Manager module defines a rich settings surface for upload limits, storage quotas, processing, and duplicate detection.

## Defined settings

| Setting | Default | Scope note |
| --- | --- | --- |
| `SufiFileManager.StorageQuota` | `1024` | Inherited setting, client-visible |
| `SufiFileManager.MaxFileSize` | `104857600` | Inherited setting, client-visible |
| `SufiFileManager.AllowedImageExtensions` | `jpg,jpeg,png,gif,webp,svg` | Inherited setting, client-visible |
| `SufiFileManager.AllowedVideoExtensions` | `mp4,webm,ogg,mov,avi` | Inherited setting, client-visible |
| `SufiFileManager.AllowedDocumentExtensions` | `pdf,doc,docx,xls,xlsx,ppt,pptx,txt` | Inherited setting, client-visible |
| `SufiFileManager.EnableWebPConversion` | `true` | Inherited setting, client-visible |
| `SufiFileManager.WebPQuality` | `80` | Inherited setting, client-visible |
| `SufiFileManager.ThumbnailWidth` | `200` | Inherited setting, client-visible |
| `SufiFileManager.ThumbnailHeight` | `200` | Inherited setting, client-visible |
| `SufiFileManager.MaxImageWidth` | `4096` | Inherited setting, client-visible |
| `SufiFileManager.MaxImageHeight` | `4096` | Inherited setting, client-visible |
| `SufiFileManager.AutoDeleteTempMediaAfterDays` | `7` | Inherited setting, not client-visible |
| `SufiFileManager.EnableDuplicateDetection` | `true` | Inherited setting, client-visible |
| `SufiFileManager.Archiving.Enabled` | `true` | Archiving worker |
| `SufiFileManager.Archiving.RetentionDays` | `90` | Default retention |
| `SufiFileManager.Archiving.BatchSize` | `100` | Archive batch size |
| `SufiFileManager.Archiving.Schedule` | `0 2 * * *` | Worker schedule |
| `SufiFileManager.Archiving.ArchiveAIFiles` | `true` | Separate AI-file retention |
| `SufiFileManager.Archiving.AIFilesRetentionDays` | unset | AI-file retention. Unset uses `RetentionDays` |
| `SufiFileManager.Storage.DefaultProvider` | `Database` | Database, file system, MinIO, or S3 |

Storage provider keys live under `SufiFileManager.Storage.Database`, `.FileSystem`, `.MinIO`, and `.S3`. Secret values stay in the settings store.

## UI integration

The Blazor package contributes general, storage, and archiving settings groups to Setting Management.

