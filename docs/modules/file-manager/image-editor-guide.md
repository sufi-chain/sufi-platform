# File Manager image editor

The admin image editor is the Blazor page at `/panel/file-manager/assets/{AssetId}/edit`.

The page requires `SufiFileManager.FileItems` and the File Manager features `SufiFileManager.Enable` and `SufiFileManager.FileItems`.

## What the page does

- Loads the selected file item
- Runs crop, resize, rotate, and other edits in the browser through `filemanager-image-editor.js`
- Saves the edited image back through File Manager

Open the page from the asset manager. Public display components stay in `SufiChain.SufiPlatform.FileManager.Blazor.Public`.

## Server-side processing

Upload-time thumbnails, WebP conversion, and resize use `IImageProcessor`. See [Image processing](plugin-development-guide.md).

## Related

- [Blazor components guide](blazor-components-guide.md)
- [Usage](usage.md)
- [Permissions](permissions.md)
