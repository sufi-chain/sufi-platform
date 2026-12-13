using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public partial class HooshvareDefinitionAppService
{
    protected IEnumerable<IPlatformHooshvareSeedSource> PlatformSeedSources =>
        LazyServiceProvider.LazyGetRequiredService<IEnumerable<IPlatformHooshvareSeedSource>>();

    protected ILocalizationTextSeeder LocalizationTextSeeder =>
        LazyServiceProvider.LazyGetRequiredService<ILocalizationTextSeeder>();

    public virtual async Task<HooshvarePlatformSeedDto> GetPlatformSeedAsync(Guid id)
    {
        var definition = await Repository.GetAsync(id);
        var snapshot = RequirePlatformSeedSnapshot(definition);
        var seed = snapshot.Definition;

        return new HooshvarePlatformSeedDto
        {
            DisplayName = ResolvePlatformSeedDisplayName(snapshot),
            SystemPrompt = ResolvePlatformSeedSystemPrompt(snapshot),
            ShortcutPromptsJson = seed.ShortcutPromptsJson,
            PersistChatSession = seed.PersistChatSession,
            IsPublic = seed.IsPublic,
            AllowUserModelSelection = seed.AllowUserModelSelection,
            AllowedModelConfigurationIds = seed.AllowedModelConfigurationIds?.Distinct().ToList() ?? [],
            RuntimeOptions = seed.RuntimeOptions ?? new HooshvareRuntimeOptions()
        };
    }

    [Authorize(AIHooshvarePermissions.Edit)]
    public virtual async Task RestorePlatformSeedLocalizationAsync(Guid id)
    {
        var definition = await Repository.GetAsync(id);
        var snapshot = RequirePlatformSeedSnapshot(definition);
        if (snapshot.Texts == null || string.IsNullOrWhiteSpace(snapshot.Definition.LocalizationResourceName))
        {
            return;
        }

        await PlatformHooshvareLocalizationSeeder.SeedAsync(
            LocalizationTextSeeder,
            snapshot.Definition.LocalizationResourceName,
            definition.Key!,
            snapshot.Texts,
            CurrentTenant.Id,
            overwriteTenantOwnedTexts: true);
    }

    protected virtual PlatformHooshvareSeedSnapshot RequirePlatformSeedSnapshot(HooshvareDefinition definition)
    {
        if (!definition.IsStatic || string.IsNullOrWhiteSpace(definition.Key))
        {
            throw new BusinessException(AIHooshvareErrorCodes.PlatformSeedNotFound)
                .WithData("Id", definition.Id);
        }

        var snapshot = PlatformSeedSources
            .SelectMany(source => source.GetSnapshots())
            .FirstOrDefault(item => string.Equals(item.Key, definition.Key, StringComparison.Ordinal));

        if (snapshot?.Definition == null)
        {
            throw new BusinessException(AIHooshvareErrorCodes.PlatformSeedNotFound)
                .WithData("Key", definition.Key);
        }

        return snapshot;
    }

    protected virtual string ResolvePlatformSeedDisplayName(PlatformHooshvareSeedSnapshot snapshot)
    {
        if (snapshot.Texts?.DisplayName is { Count: > 0 } names)
        {
            return PickSeedCultureText(names, CultureInfo.CurrentUICulture.Name);
        }

        return snapshot.Definition.DisplayName ?? string.Empty;
    }

    protected virtual string ResolvePlatformSeedSystemPrompt(PlatformHooshvareSeedSnapshot snapshot)
    {
        if (snapshot.Texts?.SystemPrompt is { Count: > 0 } prompts)
        {
            return PickSeedCultureText(prompts, "en");
        }

        var stored = snapshot.Definition.SystemPrompt ?? string.Empty;
        return HooshvareBusinessLocalizationService.IsBusinessLocalizationKey(stored)
            ? string.Empty
            : stored;
    }

    protected static string PickSeedCultureText(IReadOnlyDictionary<string, string> values, string? culture)
    {
        var preferred = NormalizeSeedCulture(culture);
        if (preferred != null)
        {
            foreach (var pair in values)
            {
                if (string.Equals(NormalizeSeedCulture(pair.Key), preferred, StringComparison.Ordinal)
                    && !string.IsNullOrWhiteSpace(pair.Value))
                {
                    return pair.Value;
                }
            }
        }

        foreach (var pair in values)
        {
            if (string.Equals(NormalizeSeedCulture(pair.Key), "en", StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(pair.Value))
            {
                return pair.Value;
            }
        }

        return values.Values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
    }

    protected static string? NormalizeSeedCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return null;
        }

        return culture.Trim().Split('-', '_')[0].ToLowerInvariant();
    }
}
