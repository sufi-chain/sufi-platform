using SufiChain.SufiPlatform.FileManager;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

/// <summary>
/// Keeps the CMS media folders (Uploads, Generated, Pages/{slug}) in the <c>cms-media</c> structure with names
/// stored as SufiCMS localization keys, so File Manager shows translated labels.
/// </summary>
public class CmsMediaFolderService : ITransientDependency
{
    public const string UploadsNameKey = "Media:Folder:Uploads";
    public const string GeneratedNameKey = "Media:Folder:Generated";
    public const string PagesNameKey = "Media:Folder:Pages";

    protected IFileStorageTrustedService FileStorage { get; }

    public CmsMediaFolderService(IFileStorageTrustedService fileStorage)
    {
        FileStorage = fileStorage;
    }

    public virtual async Task EnsureFoldersAsync()
    {
        await EnsureAsync(CMSConsts.MediaUploadsFolder, UploadsNameKey);
        await EnsureAsync(CMSConsts.MediaGeneratedFolder, GeneratedNameKey);
        await EnsureAsync(CMSConsts.MediaPagesFolder, PagesNameKey);
    }

    public virtual async Task<string> GetUploadsFolderAsync()
    {
        return (await EnsureAsync(CMSConsts.MediaUploadsFolder, UploadsNameKey)).Path;
    }

    public virtual async Task<string> GetGeneratedFolderAsync()
    {
        return (await EnsureAsync(CMSConsts.MediaGeneratedFolder, GeneratedNameKey)).Path;
    }

    /// <summary>Folder for files that belong to one page (the page slug is shown as-is).</summary>
    public virtual async Task<string> GetPageFolderAsync(string slug)
    {
        await EnsureAsync(CMSConsts.MediaPagesFolder, PagesNameKey);
        var segment = new string(slug.Trim('/').Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-').ToArray());
        var folder = await FileStorage.EnsureFolderAsync(new FileFolderEnsureRequest
        {
            StructureKey = CMSConsts.MediaStructureKey,
            Path = CMSConsts.MediaPagesFolder + "/" + (segment.Length == 0 ? "page" : segment),
            Name = slug
        });

        return folder.Path;
    }

    protected virtual Task<FileFolderReferenceDto> EnsureAsync(string path, string nameKey)
    {
        return FileStorage.EnsureFolderAsync(new FileFolderEnsureRequest
        {
            StructureKey = CMSConsts.MediaStructureKey,
            Path = path,
            Name = nameKey,
            LocalizationResourceName = CmsMediaStructureSeedContributor.ResourceName
        });
    }
}
