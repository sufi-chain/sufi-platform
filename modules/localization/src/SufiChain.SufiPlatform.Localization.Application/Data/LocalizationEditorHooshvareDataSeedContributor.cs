using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.Localization.Data;

public class LocalizationEditorHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder => ServiceProvider.GetRequiredService<HooshvareLocalizedShortcutPromptsBuilder>();
    protected global::SufiChain.SufiPlatform.Localization.ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<global::SufiChain.SufiPlatform.Localization.ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public LocalizationEditorHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        var hooshvareKey = LocalizationEditorHooshvareKeys.Key;
        var shortcutKeys = new[]
        {
            LocalizationEditorHooshvareKeys.Shortcuts.DraftTranslation,
            LocalizationEditorHooshvareKeys.Shortcuts.ImproveTone
        }.Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id)).ToList();

        return
        [
            new PlatformHooshvareSeedSnapshot
            {
                Key = hooshvareKey,
                Texts = LocalizationEditorHooshvareSeedTexts.Texts,
                Definition = new PlatformHooshvareSeedDefinition
                {
                    Key = hooshvareKey,
                    SourceModule = "Localization",
                    LocalizationResourceName = LocalizationEditorHooshvareKeys.LocalizationResourceName,
                    DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
                    Kind = HooshvareKind.Assistant,
                    Purpose = "Editor",
                    DefaultEnabled = true,
                    PersistChatSession = false,
                    IsPublic = false,
                    EntityVersion = LocalizationEditorHooshvareKeys.EntityVersion,
                    SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
                    RuntimeOptions = new HooshvareRuntimeOptions
                    {
                        UseRag = false,
                        UseMcpTools = false
                    },
                    ShortcutPromptsJson = ShortcutPromptsBuilder.BuildKeysJson(
                        LocalizationEditorHooshvareKeys.LocalizationResourceName,
                        shortcutKeys,
                        defaultCulture: "fa"),
                    ShortcutCapabilities = shortcutKeys.ToDictionary(key => key, _ => HooshvareShortcutCapability.Context, StringComparer.Ordinal)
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
