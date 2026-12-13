using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Data;

public class FormsMcpToolLocalizationSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string ResourceName = "SufiForms";

    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    public FormsMcpToolLocalizationSeedContributor(ILocalizationTextSeeder localizationTextSeeder)
    {
        LocalizationTextSeeder = localizationTextSeeder;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        foreach (var toolName in FormsMcpToolSeedTexts.ToolNames)
        {
            var texts = FormsMcpToolSeedTexts.Get(toolName);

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
