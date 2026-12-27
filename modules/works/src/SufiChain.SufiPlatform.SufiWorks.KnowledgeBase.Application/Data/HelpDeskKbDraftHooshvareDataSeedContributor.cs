using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;

public class HelpDeskKbDraftHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder => ServiceProvider.GetRequiredService<HooshvareLocalizedShortcutPromptsBuilder>();
    protected ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public HelpDeskKbDraftHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        var hooshvareKey = HelpDeskKbDraftHooshvareKeys.Key;
        var shortcutKeys = HelpDeskKbDraftHooshvareKeys.ShortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return
        [
            new PlatformHooshvareSeedSnapshot
            {
                Key = hooshvareKey,
                Texts = HelpDeskKbDraftHooshvareSeedTexts.Texts,
                Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "HelpDesk.KnowledgeBase",
            RequiredFeatureName = HelpDeskFeatures.Names.TicketingAiSuggestions,
            DefaultEnabled = true,
            LocalizationResourceName = HelpDeskKbDraftHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = HooshvareKind.Copilot,
            Purpose = "KbDraft",
            PersistChatSession = false,
            IsPublic = false,
            EntityVersion = HelpDeskKbDraftHooshvareKeys.EntityVersion,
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
                HelpDeskKbDraftHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Rag,
                StringComparer.Ordinal),
            RequiredContextKeys =
            [
                HelpDeskKbDraftHooshvareKeys.Context.ProjectId,
                HelpDeskKbDraftHooshvareKeys.Context.TicketId,
                HelpDeskKbDraftHooshvareKeys.Context.Subject,
                HelpDeskKbDraftHooshvareKeys.Context.Thread
            ]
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
