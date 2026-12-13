using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Data;

public class InboxCategoryLocalizationSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string ResourceName = "SufiCom";

    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    public InboxCategoryLocalizationSeedContributor(ILocalizationTextSeeder localizationTextSeeder)
    {
        LocalizationTextSeeder = localizationTextSeeder;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        foreach (var category in InboxCategorySeedTexts.StandardCategories)
        {
            await LocalizationTextSeeder.UpsertAsync(
                context,
                ResourceName,
                BusinessLocalizationKeys.InboxCategoryDisplayName(category),
                InboxCategorySeedTexts.GetDisplayNames(category));
        }
    }
}
