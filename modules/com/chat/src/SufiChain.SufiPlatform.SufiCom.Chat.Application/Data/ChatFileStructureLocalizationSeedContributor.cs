using System.Threading.Tasks;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Data;

/// <summary>
/// Seeds Chat file structure business localization texts independently of structure entity seeding.
/// </summary>
public class ChatFileStructureLocalizationSeedContributor : IDataSeedContributor, ITransientDependency
{
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    public ChatFileStructureLocalizationSeedContributor(ILocalizationTextSeeder localizationTextSeeder)
    {
        LocalizationTextSeeder = localizationTextSeeder;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        await LocalizationTextSeeder.UpsertStructureTextsAsync(
            ChatFileStructureSeedTexts.ResourceName,
            ChatFileStructureSeedTexts.StructureKey,
            ChatFileStructureSeedTexts.DisplayName,
            ChatFileStructureSeedTexts.Description,
            context.TenantId);
    }
}
