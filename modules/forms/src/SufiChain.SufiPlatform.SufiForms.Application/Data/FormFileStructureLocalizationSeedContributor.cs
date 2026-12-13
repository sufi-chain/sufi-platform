using System.Threading.Tasks;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Data;

/// <summary>
/// Seeds SufiForms file structure business localization texts independently of structure entity seeding.
/// </summary>
public class FormFileStructureLocalizationSeedContributor : IDataSeedContributor, ITransientDependency
{
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    public FormFileStructureLocalizationSeedContributor(ILocalizationTextSeeder localizationTextSeeder)
    {
        LocalizationTextSeeder = localizationTextSeeder;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        await LocalizationTextSeeder.UpsertStructureTextsAsync(
            FormFileStructureSeedTexts.ResourceName,
            FormFileStructureSeedTexts.StructureKey,
            FormFileStructureSeedTexts.DisplayName,
            FormFileStructureSeedTexts.Description,
            context.TenantId);
    }
}
