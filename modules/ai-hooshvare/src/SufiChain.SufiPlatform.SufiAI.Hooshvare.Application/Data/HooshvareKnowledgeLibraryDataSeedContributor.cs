using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Seeds the translated name of the shared hooshvare knowledge folder and ensures a folder for every
/// hooshvare that already uses <see cref="HooshvareRagSourceNames.HooshvareKnowledgeBase"/>.
/// </summary>
public class HooshvareKnowledgeLibraryDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    public static IReadOnlyDictionary<string, string> RootFolderName { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = "هوشواره‌ها",
            ["en"] = "Hooshvares",
            ["ar"] = "Hooshvare",
            ["es"] = "Hooshvares"
        };

    protected IHooshvareDefinitionRepository DefinitionRepository { get; }

    protected HooshvareKnowledgeFolderService FolderService { get; }

    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected ILogger<HooshvareKnowledgeLibraryDataSeedContributor> Logger { get; }

    public HooshvareKnowledgeLibraryDataSeedContributor(
        IHooshvareDefinitionRepository definitionRepository,
        HooshvareKnowledgeFolderService folderService,
        ILocalizationTextSeeder localizationTextSeeder,
        ICurrentTenant currentTenant,
        ILogger<HooshvareKnowledgeLibraryDataSeedContributor> logger)
    {
        DefinitionRepository = definitionRepository;
        FolderService = folderService;
        LocalizationTextSeeder = localizationTextSeeder;
        CurrentTenant = currentTenant;
        Logger = logger;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context.TenantId))
        {
            await LocalizationTextSeeder.UpsertAsync(
                HooshvareKnowledgeLibraryConsts.RootFolderResourceName,
                HooshvareKnowledgeLibraryConsts.RootFolderNameKey,
                RootFolderName,
                context.TenantId);

            var definitions = await DefinitionRepository.GetListAsync();
            var ensured = 0;
            foreach (var definition in definitions.Where(UsesKnowledgeLibrary))
            {
                try
                {
                    await FolderService.EnsureFolderAsync(definition);
                    ensured++;
                }
                catch (Exception exception)
                {
                    Logger.LogWarning(
                        exception,
                        "Could not ensure the hooshvare knowledge folder. HooshvareId={HooshvareId}, TenantId={TenantId}",
                        definition.Id,
                        context.TenantId);
                }
            }

            if (ensured > 0)
            {
                Logger.LogInformation(
                    "Ensured {Count} hooshvare knowledge folders for tenant {TenantId}.",
                    ensured,
                    context.TenantId);
            }
        }
    }

    protected static bool UsesKnowledgeLibrary(HooshvareDefinition definition) =>
        HooshvareRagSourceNames.IsHooshvareKnowledgeBase(definition.RuntimeOptions?.RagSourceName);
}
