using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Data;

public class HelpDeskLiveChatHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder => ServiceProvider.GetRequiredService<HooshvareLocalizedShortcutPromptsBuilder>();
    protected ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public HelpDeskLiveChatHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        return [CreateVisitorSupport()];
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

    protected virtual PlatformHooshvareSeedSnapshot CreateVisitorSupport()
    {
        var hooshvareKey = HelpDeskVisitorSupportHooshvareKeys.Key;
        var shortcutKeys = HelpDeskVisitorSupportHooshvareKeys.ShortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return new PlatformHooshvareSeedSnapshot
        {
            Key = hooshvareKey,
            Texts = HelpDeskVisitorSupportHooshvareSeedTexts.Texts,
            Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "HelpDesk.LiveChat",
            RequiredFeatureName = HelpDeskFeatures.Names.LiveChatAiHandoff,
            DefaultEnabled = true,
            LocalizationResourceName = HelpDeskVisitorSupportHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = HooshvareKind.Copilot,
            Purpose = "VisitorSupport",
            // LiveChatAiReplyHandler posts the AI reply; runtime must not also persist chat messages.
            PersistChatSession = false,
            IsPublic = true,
            HasPublicSafetyPolicy = true,
            EntityVersion = HelpDeskVisitorSupportHooshvareKeys.EntityVersion,
            SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
            RuntimeOptions = new HooshvareRuntimeOptions
            {
                UseRag = true,
                RagTopK = 5,
                RagSourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase,
                RagFilterByProjectId = true,
                UseMcpTools = true,
                AllowedMcpToolNames = HelpDeskVisitorSupportHooshvareKeys.AnonymousMcpToolNames.ToList(),
                AllowComposerEmoji = true
            },
            ShortcutPromptsJson = ShortcutPromptsBuilder.BuildKeysJson(
                HelpDeskVisitorSupportHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Rag,
                StringComparer.Ordinal),
            RequiredContextKeys =
            [
                HelpDeskVisitorSupportHooshvareKeys.Context.ProjectId,
                HelpDeskVisitorSupportHooshvareKeys.Context.SessionId,
                HelpDeskVisitorSupportHooshvareKeys.Context.Conversation
            ]
            }
        };
    }
}
