using Volo.Abp.Localization;

using Volo.Abp.Settings;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class AIHooshvareSettingDefinitionProvider : SettingDefinitionProvider

{

    public override void Define(ISettingDefinitionContext context)

    {

        context.Add(

            new SettingDefinition(

                AIHooshvareSettings.PinnedHooshvares,

                defaultValue: string.Empty,

                displayName: L("Hooshvare:Pinned"),

                description: L("Hooshvare:PinnedHint"),

                isVisibleToClients: false,

                isInherited: false),

            new SettingDefinition(

                AIHooshvareSettings.UserShortcuts,

                defaultValue: string.Empty,

                displayName: L("Hooshvare:ShortcutPrompts"),

                description: L("Hooshvare:UserShortcutsHint"),

                isVisibleToClients: false,

                isInherited: false),

            new SettingDefinition(

                AIHooshvareSettings.FactExtractionModelConfigurationId,

                defaultValue: string.Empty,

                displayName: L("Settings:Hooshvare:FactExtractionModel"),

                description: L("Settings:Hooshvare:FactExtractionModel:Hint"),

                isVisibleToClients: false,

                isInherited: true));

    }



    private static LocalizableString L(string name) =>

        LocalizableString.Create<AIHooshvareResource>(name);

}



public static class AIHooshvareSettings

{

    public const string PinnedHooshvares = "SufiAI.Hooshvare.Pinned";



    /// <summary>

    /// Marker definition. Per-hooshvare values are stored as

    /// <see cref="HooshvareUserShortcutList.SettingNamePrefix"/> + hooshvare key.

    /// </summary>

    public const string UserShortcuts = "SufiAI.Hooshvare.UserShortcuts";

    /// <summary>
    /// Optional chat-model configuration id for semantic fact extraction.
    /// Empty uses the workspace chat model. A cheaper model can be stored here later.
    /// </summary>
    public const string FactExtractionModelConfigurationId = "SufiAI.Hooshvare.Agents.FactExtractionModelConfigurationId";

}

