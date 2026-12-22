using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Hooshvare;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Features;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Data;

/// <summary>
/// Seeds the standalone CRM onboarding hooshvare definition for host and tenant scopes.
/// </summary>
public class CrmOnboardingHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    protected ILocalizationTextSeeder LocalizationTextSeeder => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();

    protected IServiceProvider ServiceProvider { get; }

    public CrmOnboardingHooshvareDataSeedContributor(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        var hooshvareKey = CrmOnboardingHooshvareKeys.Key;
        var shortcutKeys = CrmOnboardingHooshvareKeys.ShortcutIds
            .Select(id => BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, id))
            .ToList();

        return
        [
            new PlatformHooshvareSeedSnapshot
            {
                Key = hooshvareKey,
                Texts = CrmOnboardingHooshvareSeedTexts.Texts,
                Definition = new PlatformHooshvareSeedDefinition
        {
            Key = hooshvareKey,
            SourceModule = "SufiCRM.Contacts",
            RequiredFeatureName = SufiCrmFeatures.OnboardingHooshvare,
            LocalizationResourceName = CrmOnboardingHooshvareKeys.LocalizationResourceName,
            DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),
            Kind = HooshvareKind.Copilot,
            Purpose = "Onboarding",
            DefaultEnabled = true,
            PersistChatSession = true,
            IsPublic = true,
            HasPublicSafetyPolicy = true,
            EntityVersion = CrmOnboardingHooshvareKeys.EntityVersion,
            SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),
            RuntimeOptions = new HooshvareRuntimeOptions
            {
                UseMcpTools = true,
                AllowedMcpToolNames = ContactOnboardingMcpToolNames.All.ToList()
            },
            ShortcutPromptsJson = BuildShortcutKeysJson(
                CrmOnboardingHooshvareKeys.LocalizationResourceName,
                shortcutKeys,
                defaultCulture: "fa"),
            ShortcutCapabilities = shortcutKeys.ToDictionary(
                key => key,
                _ => HooshvareShortcutCapability.Mcp,
                StringComparer.Ordinal),
            RequiredContextKeys = ["invitationToken", "sessionId", "contactName"]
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

    protected static string BuildShortcutKeysJson(
        string resourceName,
        IReadOnlyList<string> localizationKeys,
        string defaultCulture)
        => HooshvareShortcutPromptsDocument.Serialize(new HooshvareShortcutPromptsDocument
        {
            Version = HooshvareShortcutPromptsDocument.CurrentVersion,
            ResourceName = resourceName,
            DefaultCulture = defaultCulture,
            Keys = localizationKeys
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Select(key => key.Trim())
                .ToList()
        });
}
