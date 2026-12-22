using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

/// <summary>
/// Seeds the public <c>cms-media</c> file structure (images incl. SVG, WebP conversion, 10 MB cap) and its
/// Uploads / Generated / Pages folders with localized names.
/// </summary>
public class CmsMediaStructureSeedContributor : IDataSeedContributor, ITransientDependency
{
    public const string ResourceName = "SufiCMS";
    public const string FontExtensions = ".woff2,.woff,.ttf,.otf";
    public const string FontMimeTypes = "font/woff2,font/woff,font/ttf,font/otf";
    public const string Extensions = ".jpg,.jpeg,.png,.gif,.webp,.avif,.svg,.ico," + FontExtensions;
    public const string MimeTypes = "image/jpeg,image/png,image/gif,image/webp,image/avif,image/svg+xml,image/x-icon,image/vnd.microsoft.icon," + FontMimeTypes;

    public static IReadOnlyDictionary<string, string> DisplayName { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "رسانه‌های وب‌سایت",
        ["en"] = "Website media",
        ["ar"] = "وسائط الموقع",
        ["es"] = "Medios del sitio web"
    };

    public static IReadOnlyDictionary<string, string> Description { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "تصاویر عمومی صفحات و نوشته‌های وب‌سایت. هر بارگذاری یا تولید تصویر فقط پس از تأیید کاربر انجام می‌شود.",
        ["en"] = "Public images used by website pages and posts. Every upload or generated image is stored only after the user confirms it.",
        ["ar"] = "الصور العامة المستخدمة في صفحات الموقع ومقالاته. يتم حفظ كل صورة مرفوعة أو مولدة فقط بعد تأكيد المستخدم.",
        ["es"] = "Imágenes públicas usadas por las páginas y entradas del sitio. Cada imagen subida o generada se guarda solo después de que el usuario la confirma."
    };

    protected IFileStructureRepository FileStructureRepository { get; }
    protected IFileFolderRepository FileFolderRepository { get; }
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }
    protected CmsMediaFolderService FolderService { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected ILogger<CmsMediaStructureSeedContributor> Logger { get; }

    public CmsMediaStructureSeedContributor(
        IFileStructureRepository fileStructureRepository,
        IFileFolderRepository fileFolderRepository,
        ILocalizationTextSeeder localizationTextSeeder,
        CmsMediaFolderService folderService,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        ILogger<CmsMediaStructureSeedContributor> logger)
    {
        FileStructureRepository = fileStructureRepository;
        FileFolderRepository = fileFolderRepository;
        LocalizationTextSeeder = localizationTextSeeder;
        FolderService = folderService;
        GuidGenerator = guidGenerator;
        CurrentTenant = currentTenant;
        Logger = logger;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context?.TenantId))
        {
            await LocalizationTextSeeder.UpsertStructureTextsAsync(
                ResourceName,
                CMSConsts.MediaStructureKey,
                DisplayName,
                Description,
                context?.TenantId);

            var structure = await FileStructureRepository.FindByKeyAsync(CMSConsts.MediaStructureKey);
            if (structure == null)
            {
                structure = new FileStructure(
                    GuidGenerator.Create(),
                    CMSConsts.MediaStructureKey,
                    DisplayName["en"],
                    FileType.Image,
                    Extensions,
                    MimeTypes,
                    CMSConsts.MaxMediaFileSizeBytes);
                structure.Apply(
                    CMSConsts.MediaStructureKey,
                    DisplayName["en"],
                    Description["en"],
                    FileType.Image,
                    Extensions,
                    MimeTypes,
                    CMSConsts.MaxMediaFileSizeBytes,
                    minImageWidth: null,
                    minImageHeight: null,
                    maxImageWidth: null,
                    maxImageHeight: null,
                    isMultiple: true,
                    maxCount: null,
                    isRequired: false,
                    generateThumbnail: true,
                    thumbnailWidth: 200,
                    thumbnailHeight: 200,
                    enableWebPConversion: true,
                    webPQuality: 85,
                    resizeLargeImages: true,
                    storageProvider: null,
                    isPublicAccess: true,
                    baseUrl: null);

                await FileStructureRepository.InsertAsync(structure, autoSave: true);
                Logger.LogInformation("Seeded CMS media file structure {StructureKey}.", CMSConsts.MediaStructureKey);
            }
            else
            {
                var extensions = MergeList(structure.AllowedExtensions, FontExtensions);
                var mimeTypes = MergeList(structure.AllowedMimeTypes, FontMimeTypes);
                if (!string.Equals(extensions, structure.AllowedExtensions, StringComparison.Ordinal)
                    || !string.Equals(mimeTypes, structure.AllowedMimeTypes, StringComparison.Ordinal))
                {
                    structure.SetAllowedTypes(structure.AllowedFileTypes, extensions, mimeTypes);
                    await FileStructureRepository.UpdateAsync(structure, autoSave: true);
                }
            }

            await EnsureRootFolderAsync(structure);
            await FolderService.EnsureFoldersAsync();
        }
    }

    private static string MergeList(string? current, string additions)
    {
        var items = (current ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        foreach (var addition in additions.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!items.Contains(addition, StringComparer.OrdinalIgnoreCase))
            {
                items.Add(addition);
            }
        }

        return string.Join(",", items);
    }

    protected virtual async Task EnsureRootFolderAsync(FileStructure structure)
    {
        var path = "/" + structure.Key;
        var existing = await FileFolderRepository.FindByPathAsync(path, CurrentTenant.Id);
        if (existing != null)
        {
            return;
        }

        var folder = new FileFolder(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            structure.DisplayName,
            path,
            FolderType.Structure,
            structureKey: structure.Key);
        folder.SetDisplayProperties("folder", null, structure.Description);
        await FileFolderRepository.InsertAsync(folder, autoSave: true);
    }
}
