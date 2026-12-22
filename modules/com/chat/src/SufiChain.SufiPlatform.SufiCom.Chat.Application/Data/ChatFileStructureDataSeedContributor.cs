using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCom.Chat.Configuration;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Data;

/// <summary>
/// Seeds the Chat attachments file structure when FileManager is configured.
/// </summary>
public class ChatFileStructureDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    protected IFileStructureRepository FileStructureRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected ChatOptions ChatOptions { get; }
    protected FileManagerOptions FileManagerOptions { get; }
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }
    protected ILogger<ChatFileStructureDataSeedContributor> Logger { get; }

    public ChatFileStructureDataSeedContributor(
        IFileStructureRepository fileStructureRepository,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IOptions<ChatOptions> chatOptions,
        IOptions<FileManagerOptions> fileManagerOptions,
        ILocalizationTextSeeder localizationTextSeeder,
        ILogger<ChatFileStructureDataSeedContributor> logger)
    {
        FileStructureRepository = fileStructureRepository;
        GuidGenerator = guidGenerator;
        CurrentTenant = currentTenant;
        ChatOptions = chatOptions.Value;
        FileManagerOptions = fileManagerOptions.Value;
        LocalizationTextSeeder = localizationTextSeeder;
        Logger = logger;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context?.TenantId))
        {
            if (!ChatOptions.SeedFileStructure)
            {
                Logger.LogDebug("Chat file structure seeding is disabled. TenantId={TenantId}", context?.TenantId);
                return;
            }

            ChatOptions.AddDefaultFileStructure(FileManagerOptions);

            await LocalizationTextSeeder.UpsertStructureTextsAsync(
                ChatFileStructureSeedTexts.ResourceName,
                ChatFileStructureSeedTexts.StructureKey,
                ChatFileStructureSeedTexts.DisplayName,
                ChatFileStructureSeedTexts.Description,
                context?.TenantId);

            var config = FileManagerOptions.Structures
                .Find(structure => structure.Key == ChatFileStructureKeys.Attachments);

            if (config == null)
            {
                Logger.LogWarning("Chat attachments file structure configuration was not found.");
                return;
            }

            var existing = await FileStructureRepository.FindByKeyAsync(config.Key);
            if (existing != null)
            {
                return;
            }

            var entity = new FileStructure(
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
                "Seeded Chat file structure '{StructureKey}' with ID {Id}.",
                config.Key,
                entity.Id);
        }
    }
}
