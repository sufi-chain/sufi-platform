using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

public class HelpDeskTicketingHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder => ServiceProvider.GetRequiredService<HooshvareLocalizedShortcutPromptsBuilder>();
    protected ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public HelpDeskTicketingHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        return [CreateAgentReply(), CreateTicketTriage(), CreateBoard()];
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

    protected virtual PlatformHooshvareSeedSnapshot CreateAgentReply()
    {
        var hooshvareKey = HelpDeskAgentReplyHooshvareKeys.Key;
        var shortcutKeys = HelpDeskAgentReplyHooshvareKeys.ShortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return new PlatformHooshvareSeedSnapshot
        {
            Key = hooshvareKey,
            Texts = HelpDeskAgentReplyHooshvareSeedTexts.Texts,
            Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "HelpDesk.Ticketing",
            RequiredFeatureName = HelpDeskFeatures.Names.TicketingAiSuggestions,
            DefaultEnabled = true,
            LocalizationResourceName = HelpDeskAgentReplyHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = HooshvareKind.Copilot,
            Purpose = "AgentReply",
            PersistChatSession = false,
            IsPublic = false,
            EntityVersion = HelpDeskAgentReplyHooshvareKeys.EntityVersion,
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
                HelpDeskAgentReplyHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Rag,
                StringComparer.Ordinal),
            RequiredContextKeys =
            [
                HelpDeskAgentReplyHooshvareKeys.Context.ProjectId,
                HelpDeskAgentReplyHooshvareKeys.Context.TicketId,
                HelpDeskAgentReplyHooshvareKeys.Context.Subject,
                HelpDeskAgentReplyHooshvareKeys.Context.Description,
                HelpDeskAgentReplyHooshvareKeys.Context.Thread
            ]
            }
        };
    }

    protected virtual PlatformHooshvareSeedSnapshot CreateTicketTriage()
    {
        var hooshvareKey = HelpDeskTicketTriageHooshvareKeys.Key;
        var shortcutKeys = HelpDeskTicketTriageHooshvareKeys.ShortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return new PlatformHooshvareSeedSnapshot
        {
            Key = hooshvareKey,
            Texts = HelpDeskTicketTriageHooshvareSeedTexts.Texts,
            Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "HelpDesk.Ticketing",
            RequiredFeatureName = HelpDeskFeatures.Names.TicketingAiSuggestions,
            DefaultEnabled = true,
            LocalizationResourceName = HelpDeskTicketTriageHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = HooshvareKind.Assistant,
            Purpose = "TicketTriage",
            PersistChatSession = false,
            IsPublic = false,
            EntityVersion = HelpDeskTicketTriageHooshvareKeys.EntityVersion,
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
                HelpDeskTicketTriageHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Rag,
                StringComparer.Ordinal),
            RequiredContextKeys =
            [
                HelpDeskTicketTriageHooshvareKeys.Context.ProjectId,
                HelpDeskTicketTriageHooshvareKeys.Context.TicketId,
                HelpDeskTicketTriageHooshvareKeys.Context.Subject,
                HelpDeskTicketTriageHooshvareKeys.Context.Description,
                HelpDeskTicketTriageHooshvareKeys.Context.Thread
            ]
            }
        };
    }

    protected virtual PlatformHooshvareSeedSnapshot CreateBoard()
    {
        var hooshvareKey = HelpDeskBoardHooshvareKeys.Key;
        var shortcutKeys = HelpDeskBoardHooshvareKeys.ShortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return new PlatformHooshvareSeedSnapshot
        {
            Key = hooshvareKey,
            Texts = HelpDeskBoardHooshvareSeedTexts.Texts,
            Definition = new PlatformHooshvareSeedDefinition
            {
                Key = hooshvareKey,
                SourceModule = "HelpDesk.Ticketing",
                RequiredFeatureName = HelpDeskFeatures.Names.TicketingAiSuggestions,
                DefaultEnabled = true,
                LocalizationResourceName = HelpDeskBoardHooshvareKeys.LocalizationResourceName,
                DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
                Kind = HooshvareKind.Assistant,
                Purpose = "Board",
                PersistChatSession = false,
                IsPublic = false,
                EntityVersion = HelpDeskBoardHooshvareKeys.EntityVersion,
                SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
                RuntimeOptions = new HooshvareRuntimeOptions
                {
                    UseRag = false,
                    UseMcpTools = true,
                    AllowedMcpToolNames =
                    [
                        HelpDeskBoardHooshvareKeys.Tools.Summarize,
                        HelpDeskBoardHooshvareKeys.Tools.FindStuck,
                        HelpDeskBoardHooshvareKeys.Tools.SuggestRebalance
                    ]
                },
                ShortcutPromptsJson = ShortcutPromptsBuilder.BuildKeysJson(
                    HelpDeskBoardHooshvareKeys.LocalizationResourceName,
                    shortcutKeys,
                    defaultCulture: "fa"),
                ShortcutCapabilities = shortcutKeys.ToDictionary(
                    key => key,
                    _ => HooshvareShortcutCapability.Mcp,
                    StringComparer.Ordinal),
                RequiredContextKeys =
                [
                    HelpDeskBoardHooshvareKeys.Context.ProjectId,
                    HelpDeskBoardHooshvareKeys.Context.BoardId
                ]
            }
        };
    }
}
