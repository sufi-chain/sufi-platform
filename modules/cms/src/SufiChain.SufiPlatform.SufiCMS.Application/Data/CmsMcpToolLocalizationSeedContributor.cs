using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Data;

public class CmsMcpToolLocalizationSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string ResourceName = "SufiCMS";

    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    public CmsMcpToolLocalizationSeedContributor(ILocalizationTextSeeder localizationTextSeeder)
    {
        LocalizationTextSeeder = localizationTextSeeder;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        foreach (var toolName in CmsMcpToolSeedTexts.ToolNames)
        {
            var texts = CmsMcpToolSeedTexts.Get(toolName);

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
