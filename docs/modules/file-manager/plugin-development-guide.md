# File Manager image processing

File Manager processes images through `IImageProcessor` in `SufiChain.SufiPlatform.FileManager.Processing`. The default implementation is `ImageProcessor`.

This module does not ship an `IMediaPlugin` discovery system. Replace `IImageProcessor` when you need different thumbnail, WebP, resize, or validation behavior.

## `IImageProcessor`

| Method | Purpose |
| --- | --- |
| `GenerateThumbnailAsync` | Create a thumbnail at the requested width and height |
| `ConvertToWebPAsync` | Convert image bytes to WebP |
| `GetDimensionsAsync` | Read width and height |
| `ResizeAsync` | Resize while keeping aspect ratio within max width and height |
| `IsValidImageAsync` | Check that the bytes match the declared MIME type |
| `GetImageFormatAsync` | Detect the image format |

Upload processing uses the file structure flags for thumbnails and WebP conversion. See [Configuration](configuration.md) and [Settings](settings.md).

## Replace the processor

```csharp
public override void ConfigureServices(ServiceConfigurationContext context)
{
    context.Services.Replace(ServiceDescriptor.Transient<IImageProcessor, MyImageProcessor>());
}
```

Keep the replacement registered in the host or in your own module. Do not add product rules to File Manager itself.

## Related

- [Image Editor](image-editor-guide.md)
- [Extending](extending.md)
- [API](api.md)
