using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.SufiForms.FileStructure;

namespace SufiChain.SufiPlatform.SufiForms.Configuration;

/// <summary>
/// SufiForms module startup options.
/// </summary>
public class SufiFormsOptions
{
    /// <summary>
    /// When <c>true</c>, the <c>FormFileStructureDataSeedContributor</c> seeds
    /// the shared import/export FileManager structure.
    /// </summary>
    public bool SeedFileStructure { get; set; } = true;

    /// <summary>
    /// Registers the shared <see cref="SufiFormsFileStructureKeys.ImportExport"/> structure with FileManager.
    /// Import and export files are scoped by folder path — not separate structure keys.
    /// </summary>
    public void AddDefaultFileStructure(FileManagerOptions fileManagerOptions)
    {
        if (fileManagerOptions.Structures.Exists(s => s.Key == SufiFormsFileStructureKeys.ImportExport))
        {
            return;
        }

        fileManagerOptions.DefineStructure(SufiFormsFileStructureKeys.ImportExport)
            .WithDisplayNameKey($"Structure:{SufiFormsFileStructureKeys.ImportExport}:DisplayName")
            .WithDescriptionKey($"Structure:{SufiFormsFileStructureKeys.ImportExport}:Description")
            .WithLocalizationResource("SufiForms")
            .ForFileTypes(FileType.Document)
            .AllowExtensions("csv")
            .AlsoAllowMimeTypes("text/csv", "application/csv", "text/plain")
            .WithMaxSize(100.MB())
            .MultipleFiles()
            .IsPublic(false)
            .IsStatic(true);
    }
}
