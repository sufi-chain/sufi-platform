using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiCMS.Features;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using CmsShortcuts = SufiChain.SufiPlatform.SufiCMS.SufiCMSHooshvareKeys.Shortcuts;

namespace SufiChain.SufiPlatform.SufiCMS.Data;

/// <summary>
/// Seeds the SiteBuilder, Writer and SiteOps Hooshvares through the shared platform seeder.
/// Tenant-aware and idempotent. RAG is off: the site itself (tokens, classes, pages, media) is read
/// through MCP tools, and every write is a draft or a pending action the user confirms.
/// </summary>
public class SufiCMSHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected HooshvareLocalizedShortcutPromptsBuilder ShortcutPromptsBuilder => ServiceProvider.GetRequiredService<HooshvareLocalizedShortcutPromptsBuilder>();
    protected ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public SufiCMSHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        return
        [
            CreateSnapshot(
                SufiCMSHooshvareKeys.SiteBuilder,
                "SiteBuilder",
                SufiCMSHooshvareSeedTexts.SiteBuilder.Texts,
                SufiCMSHooshvareKeys.Tools.SiteBuilderTools,
                [
                    CmsShortcuts.SiteBuilder.AddSection,
                    CmsShortcuts.SiteBuilder.ImproveSection,
                    CmsShortcuts.SiteBuilder.ProposeDesignSystem
                ],
                [SufiCMSHooshvareKeys.Context.Surface]),
            CreateSnapshot(
                SufiCMSHooshvareKeys.Writer,
                "Writer",
                SufiCMSHooshvareSeedTexts.Writer.Texts,
                SufiCMSHooshvareKeys.Tools.WriterTools,
                [
                    CmsShortcuts.Writer.DraftPost,
                    CmsShortcuts.Writer.Rewrite,
                    CmsShortcuts.Writer.SeoMeta,
                    CmsShortcuts.Writer.Translate
                ],
                [SufiCMSHooshvareKeys.Context.Culture]),
            CreateSnapshot(
                SufiCMSHooshvareKeys.SiteOps,
                "SiteOps",
                SufiCMSHooshvareSeedTexts.SiteOps.Texts,
                SufiCMSHooshvareKeys.Tools.SiteOpsTools,
                [
                    CmsShortcuts.SiteOps.AuditSite,
                    CmsShortcuts.SiteOps.AccessibilityCheck,
                    CmsShortcuts.SiteOps.PerformanceCheck,
                    CmsShortcuts.SiteOps.SuggestRedirects,
                    CmsShortcuts.SiteOps.ExplainTrend,
                    CmsShortcuts.SiteOps.DraftReply
                ],
                [SufiCMSHooshvareKeys.Context.Surface])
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
        string[] toolNames,
        string[] shortcutIds,
        string[] requiredContextKeys)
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
            SourceModule = "SufiCMS",
            RequiredFeatureName = CMSFeatures.EnableHooshvares,
            LocalizationResourceName = SufiCMSHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = HooshvareKind.Copilot,
            Purpose = purpose,
            DefaultEnabled = true,
            PersistChatSession = true,
            IsPublic = false,
            EntityVersion = SufiCMSHooshvareKeys.EntityVersion,
            SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
            RuntimeOptions = new HooshvareRuntimeOptions
            {
                UseRag = false,
                UseMcpTools = true,
                AllowedMcpToolNames = toolNames.ToList(),
                AllowComposerAttachment = true
            },
            ShortcutPromptsJson = ShortcutPromptsBuilder.BuildKeysJson(
                SufiCMSHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Mcp,
                StringComparer.Ordinal),
            RequiredContextKeys = requiredContextKeys.ToList()
            }
        };
    }
}
