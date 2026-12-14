using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Data;

public class SufiComTemplateEditorHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder { get; }
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder { get; }
    protected ILocalizationTextSeeder LocalizationTextSeeder { get; }

    public SufiComTemplateEditorHooshvareDataSeedContributor(
        IPlatformHooshvareDefinitionSeeder seeder,
        HooshvareLocalizedShortcutPromptsBuilder shortcutPromptsBuilder,
        ILocalizationTextSeeder localizationTextSeeder)
    {
        Seeder = seeder;
        ShortcutPromptsBuilder = shortcutPromptsBuilder;
        LocalizationTextSeeder = localizationTextSeeder;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        var hooshvareKey = SufiComTemplateEditorHooshvareKeys.Key;
        var shortcutKeys = SufiComTemplateEditorHooshvareKeys.ShortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return
        [
            new PlatformHooshvareSeedSnapshot
            {
                Key = hooshvareKey,
                Texts = SufiComTemplateEditorHooshvareSeedTexts.Texts,
                Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "SufiCom",
            RequiredFeatureName = SufiComFeatures.Names.Templates,
            LocalizationResourceName = SufiComTemplateEditorHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = HooshvareKind.Copilot,
            Purpose = "TemplateEditor",
            DefaultEnabled = true,
            PersistChatSession = false,
            IsPublic = false,
            EntityVersion = SufiComTemplateEditorHooshvareKeys.EntityVersion,
            SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
            ShortcutPromptsJson = ShortcutPromptsBuilder.BuildKeysJson(
                SufiComTemplateEditorHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Context,
                StringComparer.Ordinal),
            RequiredContextKeys = ["channel", "culture", "subject", "body", "placeholders"]
                }
            }
        ];
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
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
