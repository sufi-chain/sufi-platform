# File Manager Permissions

The module defines these permission areas:

| Permission | Purpose |
| --- | --- |
| `SufiFileManager.FileItems` | Access file-item functionality |
| `SufiFileManager.FileItems.Create` | Create/upload file items |
| `SufiFileManager.FileItems.Update` | Update file items |
| `SufiFileManager.FileItems.Delete` | Delete file items |
| `SufiFileManager.FileStructures` | Access file-structure functionality |
| `SufiFileManager.FileStructures.Create` | Create file structures |
| `SufiFileManager.FileStructures.Update` | Update file structures |
| `SufiFileManager.FileStructures.Delete` | Delete file structures |
| `SufiFileManager.Settings` | Open File Manager settings |
| `SufiFileManager.StorageSettings` | Manage storage settings |
| `SufiFileManager.ArchivingSettings` | Manage archiving settings |

## Notes

These permissions are defined in the application contracts layer and should be used to protect administrative file-management workflows.
