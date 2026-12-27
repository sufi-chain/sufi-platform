using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

/// <summary>
/// Seeds HelpDesk ticket-event inbox category display names into the SufiCom
/// business localization resource so the inbox sidebar can resolve them.
/// </summary>
public class TicketingInboxCategoryLocalizationSeedContributor : IDataSeedContributor, ITransientDependency
{
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    public TicketingInboxCategoryLocalizationSeedContributor(ILocalizationTextSeeder localizationTextSeeder)
    {
        LocalizationTextSeeder = localizationTextSeeder;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        foreach (var category in TicketingInboxCategorySeedTexts.Categories)
        {
            await LocalizationTextSeeder.UpsertAsync(
                context,
                TicketingInboxCategorySeedTexts.SufiComResourceName,
                BusinessLocalizationKeys.InboxCategoryDisplayName(category),
                TicketingInboxCategorySeedTexts.GetDisplayNames(category));
        }
    }
}
