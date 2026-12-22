using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Data;

public class ChatHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder => ServiceProvider.GetRequiredService<HooshvareLocalizedShortcutPromptsBuilder>();
    protected ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public ChatHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        return
        [
            CreateSnapshot(
                ChatHooshvareKeys.OperatorReply.Key,
                ChatHooshvareSeedTexts.OperatorReply.Texts,
                ChatHooshvareKeys.OperatorReply.ShortcutIds,
                HooshvareKind.Copilot,
                "OperatorReply",
                persistChatSession: false,
                isPublic: false),
            CreateSnapshot(
                ChatHooshvareKeys.PublicAssistant.Key,
                ChatHooshvareSeedTexts.PublicAssistant.Texts,
                ChatHooshvareKeys.PublicAssistant.ShortcutIds,
                HooshvareKind.Assistant,
                "PublicAssistant",
                persistChatSession: true,
                isPublic: true),
            CreateSnapshot(
                ChatHooshvareKeys.HomeAgent.Key,
                ChatHooshvareSeedTexts.HomeAgent.Texts,
                ChatHooshvareKeys.HomeAgent.ShortcutIds,
                HooshvareKind.Agent,
                "HomeAgent",
                persistChatSession: true,
                isPublic: false,
                requiredFeatureName: SufiAiHooshvaresFeatures.Agents,
                entityVersion: ChatHooshvareKeys.HomeAgentEntityVersion)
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

    protected virtual PlatformHooshvareSeedSnapshot CreateSnapshot(
        string hooshvareKey,
        HooshvareSeedTexts texts,
        IReadOnlyList<string> shortcutIds,
        HooshvareKind kind,
        string purpose,
        bool persistChatSession,
        bool isPublic,
        string? requiredFeatureName = null,
        int? entityVersion = null)
    {
        var shortcutKeys = shortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return new PlatformHooshvareSeedSnapshot
        {
            Key = hooshvareKey,
            Texts = texts,
            Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "SufiCom.Chat",
            RequiredFeatureName = string.IsNullOrWhiteSpace(requiredFeatureName)
                ? ChatFeatures.Ai.Enable
                : requiredFeatureName,
            LocalizationResourceName = ChatHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = kind,
            Purpose = purpose,
            DefaultEnabled = true,
            PersistChatSession = persistChatSession,
            IsPublic = isPublic,
            HasPublicSafetyPolicy = isPublic,
            EntityVersion = entityVersion ?? ChatHooshvareKeys.EntityVersion,
            SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
            RuntimeOptions = new HooshvareRuntimeOptions
            {
                UseWebSearch = false,
                UseMcpTools = false,
                UseRag = false,
                AllowedMcpToolNames = []
            },
            ShortcutPromptsJson = shortcutKeys.Count == 0
                ? null
                : ShortcutPromptsBuilder.BuildKeysJson(
                    ChatHooshvareKeys.LocalizationResourceName,
                    shortcutKeys,
                    defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Context,
                StringComparer.Ordinal),
            RequiredContextKeys = kind == HooshvareKind.Agent || isPublic
                ? []
                : ["conversation", "customer", "channel"]
            }
        };
    }
}
