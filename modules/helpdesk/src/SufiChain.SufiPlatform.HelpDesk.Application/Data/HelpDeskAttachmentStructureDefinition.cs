using System.Linq;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

namespace SufiChain.SufiPlatform.HelpDesk.Data;

/// <summary>
/// Single definition of the HelpDeskAttachments file structure used by startup options and tenant seeding.
/// </summary>
public static class HelpDeskAttachmentStructureDefinition
{
    /// <summary>Matches <c>100.MB()</c> on the HelpDeskAttachments structure.</summary>
    public static readonly long MaxAttachmentBytes = 100.MB();

    public static long ResolveMaxBytes(FileManagerOptions? options, string? structureKey = null)
    {
        var key = string.IsNullOrWhiteSpace(structureKey)
            ? HelpDeskConsts.AttachmentStructureKey
            : structureKey;
        var configured = options?.Structures.FirstOrDefault(structure => structure.Key == key);
        return configured is { MaxFileSize: > 0 } ? configured.MaxFileSize : MaxAttachmentBytes;
    }

    public static void Apply(FileManagerOptions options)
    {
        DefineIfMissing(options, HelpDeskConsts.AttachmentStructureKey, isPublic: true);
        DefineIfMissing(options, HelpDeskConsts.TicketAttachmentStructureKey, isPublic: false);
    }

    private static void DefineIfMissing(FileManagerOptions options, string key, bool isPublic)
    {
        if (options.Structures.Any(structure => structure.Key == key))
        {
            return;
        }

        var displayKey = isPublic
            ? "Structure:HelpDeskAttachments:DisplayName"
            : "Structure:HelpDeskTicketAttachments:DisplayName";
        var descriptionKey = isPublic
            ? "Structure:HelpDeskAttachments:Description"
            : "Structure:HelpDeskTicketAttachments:Description";

        options.DefineStructure(key)
            .WithDisplayNameKey(displayKey)
            .WithDescriptionKey(descriptionKey)
            .WithLocalizationResource(HelpDeskFileStructureSeedTexts.ResourceName)
            .ForFileTypes(FileType.Image | FileType.Document | FileType.Video)
            .AllowExtensions("jpg", "jpeg", "png", "gif", "webp", "svg", "pdf", "docx", "html", "htm", "txt", "md", "mp4", "webm", "mov")
            .AllowMimeTypes(
                "image/jpeg",
                "image/png",
                "image/gif",
                "image/webp",
                "image/svg+xml",
                "application/pdf",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                "text/html",
                "text/plain",
                "text/markdown",
                "video/mp4",
                "video/webm",
                "video/quicktime")
            .WithMaxSize(MaxAttachmentBytes)
            .MultipleFiles(KnowledgeBaseConsts.MaxArticleAttachmentCount)
            .GenerateThumbnail(true, 320, 180)
            .EnableWebPConversion(true, 80)
            .ResizeLargeImages(true)
            .IsPublic(isPublic)
            .IsStatic(true);
    }

    public static FileStructure CreateEntity(Guid id, FileStructureConfig config)
    {
        return new FileStructure(
            id,
            config.Key,
            config.DisplayName,
            config.AllowedFileTypes,
            config.AllowedExtensions,
            config.AllowedMimeTypes,
            config.MaxFileSize)
        {
            Description = config.Description,
            MinImageWidth = config.MinImageWidth,
            MinImageHeight = config.MinImageHeight,
            MaxImageWidth = config.MaxImageWidth,
            MaxImageHeight = config.MaxImageHeight,
            IsMultiple = config.IsMultiple,
            MaxCount = config.MaxCount,
            IsRequired = config.IsRequired,
            GenerateThumbnail = config.GenerateThumbnail,
            ThumbnailWidth = config.ThumbnailWidth,
            ThumbnailHeight = config.ThumbnailHeight,
            EnableWebPConversion = config.EnableWebPConversion,
            WebPQuality = config.WebPQuality,
            StorageProvider = config.StorageProvider,
            IsPublicAccess = config.IsPublicAccess,
            BaseUrl = config.BaseUrl,
            ResizeLargeImages = config.ResizeLargeImages
        };
    }
}
