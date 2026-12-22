using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiForms.Features;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Data;

/// <summary>
/// Seeds the two SufiForms Hooshvares (RecordAnalyst, RecordAssistant) via the shared
/// platform seeder. Tenant-aware and idempotent — no host-only guard. Mirrors the CMS/HelpDesk
/// contributors. RecordAnalyst is read-only (4 tools); RecordAssistant supports all 6 tools
/// with confirmation-gated mutations.
/// </summary>
public class SufiFormsHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder => ServiceProvider.GetRequiredService<HooshvareLocalizedShortcutPromptsBuilder>();
    protected ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public SufiFormsHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        return
        [
            CreateSnapshot(
                SufiFormsHooshvareKeys.RecordAnalyst,
                "RecordAnalyst",
                SufiFormsHooshvareSeedTexts.RecordAnalyst.Texts,
                [
                    SufiFormsHooshvareKeys.Shortcuts.RecordAnalyst.ListForms,
                    SufiFormsHooshvareKeys.Shortcuts.RecordAnalyst.DescribeSchema,
                    SufiFormsHooshvareKeys.Shortcuts.RecordAnalyst.QueryRecords
                ]),
            CreateSnapshot(
                SufiFormsHooshvareKeys.RecordAssistant,
                "RecordAssistant",
                SufiFormsHooshvareSeedTexts.RecordAssistant.Texts,
                [
                    SufiFormsHooshvareKeys.Shortcuts.RecordAssistant.CreateRecord,
                    SufiFormsHooshvareKeys.Shortcuts.RecordAssistant.UpdateRecord
                ])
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
        string purpose,
        HooshvareSeedTexts texts,
        string[] shortcutIds)
    {
        var shortcutKeys = shortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        var isAnalyst = string.Equals(hooshvareKey, SufiFormsHooshvareKeys.RecordAnalyst, StringComparison.Ordinal);

        var allowedTools = isAnalyst
            ? new[]
            {
                SufiFormsHooshvareKeys.Tools.ListForms,
                SufiFormsHooshvareKeys.Tools.DescribeForm,
                SufiFormsHooshvareKeys.Tools.QueryRecords,
                SufiFormsHooshvareKeys.Tools.GetRecord
            }
            : new[]
            {
                SufiFormsHooshvareKeys.Tools.ListForms,
                SufiFormsHooshvareKeys.Tools.DescribeForm,
                SufiFormsHooshvareKeys.Tools.QueryRecords,
                SufiFormsHooshvareKeys.Tools.GetRecord,
                SufiFormsHooshvareKeys.Tools.CreateRecord,
                SufiFormsHooshvareKeys.Tools.UpdateRecord
            };

        return new PlatformHooshvareSeedSnapshot
        {
            Key = hooshvareKey,
            Texts = texts,
            Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "SufiForms",
            RequiredFeatureName = SufiFormsFeatures.Enable,
            LocalizationResourceName = SufiFormsHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = isAnalyst ? HooshvareKind.Assistant : HooshvareKind.Copilot,
            Purpose = purpose,
            DefaultEnabled = true,
            PersistChatSession = false,
            IsPublic = false,
            EntityVersion = SufiFormsHooshvareKeys.EntityVersion,
            SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
            RuntimeOptions = new HooshvareRuntimeOptions
            {
                UseRag = false,
                UseMcpTools = true,
                AllowedMcpToolNames = allowedTools.ToList()
            },
            ShortcutPromptsJson = ShortcutPromptsBuilder.BuildKeysJson(
                SufiFormsHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Mcp,
                StringComparer.Ordinal),
            RequiredContextKeys = GetRequiredContextKeys(purpose)
            }
        };
    }

    protected virtual List<string> GetRequiredContextKeys(string purpose)
    {
        return purpose switch
        {
            "RecordAnalyst" =>
            [
                SufiFormsHooshvareKeys.Context.FormKey
            ],
            "RecordAssistant" =>
            [
                SufiFormsHooshvareKeys.Context.FormKey,
                SufiFormsHooshvareKeys.Context.Confirmation
            ],
            _ => []
        };
    }
}
