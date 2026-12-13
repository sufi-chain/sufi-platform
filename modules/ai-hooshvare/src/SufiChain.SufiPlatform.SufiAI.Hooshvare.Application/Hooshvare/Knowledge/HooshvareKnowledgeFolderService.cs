using SufiChain.SufiPlatform.FileManager;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

/// <summary>
/// Keeps the hooshvare knowledge folder under <see cref="HooshvareKnowledgeLibraryConsts.RootPath"/> in the AI structure.
/// The folder name stores the hooshvare display name (usually a business localization key) together with the
/// hooshvare localization resource, so file-manager views show the translated label rather than the key or id.
/// </summary>
public class HooshvareKnowledgeFolderService : ITransientDependency
{
    protected IFileStorageTrustedService FileStorage { get; }

    public HooshvareKnowledgeFolderService(IFileStorageTrustedService fileStorage)
    {
        FileStorage = fileStorage;
    }

    public virtual async Task<string> EnsureFolderAsync(HooshvareDefinition definition)
    {
        await FileStorage.EnsureFolderAsync(new FileFolderEnsureRequest
        {
            StructureKey = HooshvareKnowledgeLibraryConsts.StructureKey,
            Path = HooshvareKnowledgeLibraryConsts.RootPath,
            Name = HooshvareKnowledgeLibraryConsts.RootFolderNameKey
        });

        var folder = await FileStorage.EnsureFolderAsync(new FileFolderEnsureRequest
        {
            StructureKey = HooshvareKnowledgeLibraryConsts.StructureKey,
            Path = GetFolderPath(definition),
            Name = definition.DisplayName,
            LocalizationResourceName = definition.LocalizationResourceName
        });

        return folder.Path;
    }

    public static string GetFolderPath(HooshvareDefinition definition) =>
        HooshvareKnowledgeLibraryConsts.GetFolderPath(definition.Key, definition.Id);
}
