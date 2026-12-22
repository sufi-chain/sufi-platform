using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiForms.Configuration;
using SufiChain.SufiPlatform.SufiForms.FileStructure;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using FileStructureEntity = SufiChain.SufiPlatform.FileManager.FileStructures.FileStructure;

namespace SufiChain.SufiPlatform.SufiForms.Data;

/// <summary>
/// Seeds the shared SufiForms import/export FileManager structure when FileManager is configured.
/// Follows the Chat pattern from <c>ChatFileStructureDataSeedContributor</c>.
/// </summary>
public class FormFileStructureDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    protected IFileStructureRepository FileStructureRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected SufiFormsOptions FormsOptions { get; }
    protected FileManagerOptions FileManagerOptions { get; }
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }
    protected ILogger<FormFileStructureDataSeedContributor> Logger { get; }

    public FormFileStructureDataSeedContributor(
        IFileStructureRepository fileStructureRepository,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IOptions<SufiFormsOptions> formsOptions,
        IOptions<FileManagerOptions> fileManagerOptions,
        ILocalizationTextSeeder localizationTextSeeder,
        ILogger<FormFileStructureDataSeedContributor> logger)
    {
        FileStructureRepository = fileStructureRepository;
        GuidGenerator = guidGenerator;
        CurrentTenant = currentTenant;
        FormsOptions = formsOptions.Value;
        FileManagerOptions = fileManagerOptions.Value;
        LocalizationTextSeeder = localizationTextSeeder;
        Logger = logger;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context?.TenantId))
        {
            if (!FormsOptions.SeedFileStructure)
            {
                Logger.LogDebug("SufiForms file structure seeding is disabled. TenantId={TenantId}", context?.TenantId);
                return;
            }

            FormsOptions.AddDefaultFileStructure(FileManagerOptions);

            await LocalizationTextSeeder.UpsertStructureTextsAsync(
                FormFileStructureSeedTexts.ResourceName,
                FormFileStructureSeedTexts.StructureKey,
                FormFileStructureSeedTexts.DisplayName,
                FormFileStructureSeedTexts.Description,
                context?.TenantId);

            var config = FileManagerOptions.Structures
                .Find(s => s.Key == SufiFormsFileStructureKeys.ImportExport);

            if (config == null)
            {
                Logger.LogWarning("SufiForms file structure '{Key}' configuration was not found.", SufiFormsFileStructureKeys.ImportExport);
                return;
            }

            var existing = await FileStructureRepository.FindByKeyAsync(config.Key);
            if (existing != null)
            {
                return;
            }

            var entity = new FileStructureEntity(
                GuidGenerator.Create(),
                config.Key,
                config.DisplayName,
                config.AllowedFileTypes,
                config.AllowedExtensions,
                config.AllowedMimeTypes,
                config.MaxFileSize);
            entity.Apply(
                config.Key,
                config.DisplayName,
                config.Description,
                config.AllowedFileTypes,
                config.AllowedExtensions,
                config.AllowedMimeTypes,
                config.MaxFileSize,
                config.MinImageWidth,
                config.MinImageHeight,
                config.MaxImageWidth,
                config.MaxImageHeight,
                config.IsMultiple,
                config.MaxCount,
                config.IsRequired,
                config.GenerateThumbnail,
                config.ThumbnailWidth,
                config.ThumbnailHeight,
                config.EnableWebPConversion,
                config.WebPQuality,
                config.ResizeLargeImages,
                config.StorageProvider,
                config.IsPublicAccess,
                config.BaseUrl);

            await FileStructureRepository.InsertAsync(entity, autoSave: true);

            Logger.LogInformation(
                "Seeded SufiForms file structure '{Key}' with ID {Id}.",
                config.Key,
                entity.Id);
        }
    }
}
