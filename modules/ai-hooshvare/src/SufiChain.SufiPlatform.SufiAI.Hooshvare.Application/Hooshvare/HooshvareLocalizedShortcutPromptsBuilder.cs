using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareLocalizedShortcutPromptsBuilder : ITransientDependency
{
    public static readonly string[] SupportedCultures = ["en", "fa", "ar", "es"];

    protected AbpLocalizationOptions LocalizationOptions { get; }

    public HooshvareLocalizedShortcutPromptsBuilder(IOptions<AbpLocalizationOptions> localizationOptions)
    {
        LocalizationOptions = localizationOptions.Value;
    }

    public virtual string BuildKeysJson(
        string resourceName,
        IReadOnlyList<string> localizationKeys,
        string? defaultCulture = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceName);

        var document = new HooshvareShortcutPromptsDocument
        {
            Version = HooshvareShortcutPromptsDocument.CurrentVersion,
            ResourceName = resourceName,
            DefaultCulture = NormalizeCulture(defaultCulture) ?? GetDefaultCulture(),
            Keys = localizationKeys
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Select(key => key.Trim())
                .ToList()
        };

        return HooshvareShortcutPromptsDocument.Serialize(document);
    }

    [Obsolete("Use BuildKeysJson with business localization keys seeded via PlatformHooshvareLocalizationSeeder.")]
    public virtual string BuildJson(
        IStringLocalizerFactory localizerFactory,
        Type resourceType,
        IReadOnlyList<string> localizationKeys,
        string? defaultCulture = null)
    {
        var cultures = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var culture in SupportedCultures)
        {
            var prompts = ResolvePrompts(localizerFactory, resourceType, localizationKeys, culture);
            if (prompts.Count > 0)
            {
                cultures[culture] = prompts.ToList();
            }
        }

        var document = new HooshvareShortcutPromptsDocument
        {
            DefaultCulture = NormalizeCulture(defaultCulture) ?? GetDefaultCulture(),
            Cultures = cultures
        };

        return HooshvareShortcutPromptsDocument.Serialize(document);
    }

    protected virtual IReadOnlyList<string> ResolvePrompts(
        IStringLocalizerFactory localizerFactory,
        Type resourceType,
        IReadOnlyList<string> localizationKeys,
        string culture)
    {
        using (CultureHelper.Use(culture))
        {
            var localizer = localizerFactory.Create(resourceType);
            return localizationKeys
                .Select(key => localizer[key].Value)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }
    }

    protected virtual string GetDefaultCulture()
    {
        var firstLanguage = LocalizationOptions.Languages.FirstOrDefault()?.CultureName
                            ?? LocalizationOptions.Languages.FirstOrDefault()?.UiCultureName;
        return NormalizeCulture(firstLanguage) ?? "fa";
    }

    protected static string? NormalizeCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return null;
        }

        return culture.Trim().Split('-', '_')[0].ToLowerInvariant();
    }
}
