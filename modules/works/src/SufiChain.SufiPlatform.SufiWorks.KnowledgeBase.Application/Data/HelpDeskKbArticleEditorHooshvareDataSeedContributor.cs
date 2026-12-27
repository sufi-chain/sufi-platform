using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Hooshvare;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;

public class HelpDeskKbArticleEditorHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder => ServiceProvider.GetRequiredService<HooshvareLocalizedShortcutPromptsBuilder>();
    protected ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public HelpDeskKbArticleEditorHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        var hooshvareKey = HelpDeskKbArticleEditorHooshvareKeys.Key;
        var shortcutKeys = HelpDeskKbArticleEditorHooshvareKeys.ShortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return
        [
            new PlatformHooshvareSeedSnapshot
            {
                Key = hooshvareKey,
                Texts = HelpDeskKbArticleEditorHooshvareSeedTexts.Texts,
                Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "HelpDesk.KnowledgeBase",
            RequiredFeatureName = HelpDeskFeatures.Names.KnowledgeBaseArticleHooshvare,
            DefaultEnabled = true,
            LocalizationResourceName = HelpDeskKbArticleEditorHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = HooshvareKind.Copilot,
            Purpose = "ArticleEditor",
            PersistChatSession = false,
            IsPublic = false,
            EntityVersion = HelpDeskKbArticleEditorHooshvareKeys.EntityVersion,
            SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
            RuntimeOptions = new HooshvareRuntimeOptions
            {
                UseRag = true,
                RagTopK = 5,
                RagSourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase,
                RagFilterByProjectId = true,
                UseMcpTools = false
            },
            ShortcutPromptsJson = ShortcutPromptsBuilder.BuildKeysJson(
                HelpDeskKbArticleEditorHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Context,
                StringComparer.Ordinal),
            RequiredContextKeys = ["projectId", "articleId", "versionId", "body", "culture", "operation"]
                }
            }
        ];
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (ServiceProvider.GetService<IPlatformHooshvareDefinitionSeeder>() is null)
        {
            return;
        }

        foreach (var snapshot in GetSnapshots())
        {
            await PlatformHooshvareLocalizationSeeder.SeedAsync(
                LocalizationTextSeeder,
                snapshot.Definition.LocalizationResourceName!,
                snapshot.Key,
                snapshot.Texts!,
                context.TenantId);
            await Seeder.SeedAsync(snapshot.Definition, context);
        }
    }
}
