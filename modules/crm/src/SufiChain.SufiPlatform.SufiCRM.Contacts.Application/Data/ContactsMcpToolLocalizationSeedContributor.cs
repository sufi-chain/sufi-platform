using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Data;

public class ContactsMcpToolLocalizationSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string ResourceName = "SufiCRMContacts";

    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    public ContactsMcpToolLocalizationSeedContributor(ILocalizationTextSeeder localizationTextSeeder)
    {
        LocalizationTextSeeder = localizationTextSeeder;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        foreach (var toolName in ContactOnboardingMcpToolNames.All)
        {
            var texts = ContactsMcpToolSeedTexts.Get(toolName);

            await LocalizationTextSeeder.UpsertAsync(
                context,
                ResourceName,
                BusinessLocalizationKeys.McpToolDisplayName(toolName),
                texts.DisplayNames);

            await LocalizationTextSeeder.UpsertAsync(
                context,
                ResourceName,
                BusinessLocalizationKeys.McpToolDescription(toolName),
                texts.Descriptions);
        }
    }
}
