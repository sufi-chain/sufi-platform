using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;

public class HelpDeskKbGuidanceMcpToolLocalizationSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly ILocalizationTextSeeder _localizationTextSeeder;

    public HelpDeskKbGuidanceMcpToolLocalizationSeedContributor(ILocalizationTextSeeder localizationTextSeeder)
    {
        _localizationTextSeeder = localizationTextSeeder;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        await _localizationTextSeeder.UpsertAsync(
            context,
            "KnowledgeBase",
            BusinessLocalizationKeys.McpToolDisplayName(HelpDeskKbGuidanceMcpToolSeedTexts.GetArticleEvidence),
            HelpDeskKbGuidanceMcpToolSeedTexts.EvidenceDisplayNames);

        await _localizationTextSeeder.UpsertAsync(
            context,
            "KnowledgeBase",
            BusinessLocalizationKeys.McpToolDescription(HelpDeskKbGuidanceMcpToolSeedTexts.GetArticleEvidence),
            HelpDeskKbGuidanceMcpToolSeedTexts.EvidenceDescriptions);

        await _localizationTextSeeder.UpsertAsync(
            context,
            "KnowledgeBase",
            BusinessLocalizationKeys.McpToolDisplayName(HelpDeskKbGuidanceMcpToolSeedTexts.SearchProjectGuidance),
            HelpDeskKbGuidanceMcpToolSeedTexts.DisplayNames);

        await _localizationTextSeeder.UpsertAsync(
            context,
            "KnowledgeBase",
            BusinessLocalizationKeys.McpToolDescription(HelpDeskKbGuidanceMcpToolSeedTexts.SearchProjectGuidance),
            HelpDeskKbGuidanceMcpToolSeedTexts.Descriptions);
    }
}
