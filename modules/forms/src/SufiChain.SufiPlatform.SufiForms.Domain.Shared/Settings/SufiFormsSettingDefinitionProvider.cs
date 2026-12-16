using SufiChain.SufiPlatform.SufiForms.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiForms.Settings;

public class SufiFormsSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                SufiFormsSettings.MaxExportRows,
                defaultValue: SufiFormsConsts.DefaultMaxExportRows.ToString(),
                displayName: L("Setting:SufiForms.MaxExportRows"),
                description: L("Setting:SufiForms.MaxExportRows.Description"),
                isVisibleToClients: false),

            new SettingDefinition(
                SufiFormsSettings.MaxImportFileSizeBytes,
                defaultValue: SufiFormsConsts.DefaultMaxImportFileSizeBytes.ToString(),
                displayName: L("Setting:SufiForms.MaxImportFileSizeBytes"),
                description: L("Setting:SufiForms.MaxImportFileSizeBytes.Description"),
                isVisibleToClients: false),

            new SettingDefinition(
                SufiFormsSettings.AgentFillSessionIdleTimeout,
                defaultValue: SufiFormsConsts.DefaultAgentFillSessionIdleTimeout,
                displayName: L("Setting:SufiForms.AgentFillSessionIdleTimeout"),
                description: L("Setting:SufiForms.AgentFillSessionIdleTimeout.Description"),
                isVisibleToClients: false),

            new SettingDefinition(
                SufiFormsSettings.AgentFillEnabled,
                defaultValue: "false",
                displayName: L("Setting:SufiForms.AgentFillEnabled"),
                description: L("Setting:SufiForms.AgentFillEnabled.Description"),
                isVisibleToClients: false));
    }

    private static LocalizableString L(string name) =>
        LocalizableString.Create<SufiFormsResource>(name);
}
