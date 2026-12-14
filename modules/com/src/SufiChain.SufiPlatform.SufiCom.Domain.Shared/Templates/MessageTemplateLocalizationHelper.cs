using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Resolves user-facing labels for well-known message template keys.
/// </summary>
public static class MessageTemplateLocalizationHelper
{
    private static readonly Dictionary<string, string> KnownTemplateLocalizationKeys =
        new(StringComparer.Ordinal)
        {
            [StandardMessageTemplates.Layout] = $"TextTemplate:{StandardMessageTemplates.Layout}",
            [StandardMessageTemplates.Message] = $"TextTemplate:{StandardMessageTemplates.Message}",
        };

    public static string ResolveDisplayName(IStringLocalizer<SufiComResource> localizer, string templateKey)
    {
        if (string.IsNullOrWhiteSpace(templateKey))
        {
            return string.Empty;
        }

        if (!KnownTemplateLocalizationKeys.TryGetValue(templateKey, out var localizationKey))
        {
            localizationKey = $"TextTemplate:{templateKey}";
        }

        var localized = localizer[localizationKey].Value;
        return string.IsNullOrWhiteSpace(localized) || string.Equals(localized, localizationKey, StringComparison.Ordinal)
            ? templateKey
            : localized;
    }

    public static string ResolveDisplayName(IStringLocalizer localizer, string templateKey)
    {
        if (string.IsNullOrWhiteSpace(templateKey))
        {
            return string.Empty;
        }

        if (!KnownTemplateLocalizationKeys.TryGetValue(templateKey, out var localizationKey))
        {
            localizationKey = $"TextTemplate:{templateKey}";
        }

        var localized = localizer[localizationKey].Value;
        return string.IsNullOrWhiteSpace(localized) || string.Equals(localized, localizationKey, StringComparison.Ordinal)
            ? templateKey
            : localized;
    }

    public static string? ResolveDescription(IStringLocalizer localizer, string templateKey, string? fallbackDescription = null)
    {
        if (string.IsNullOrWhiteSpace(templateKey))
        {
            return fallbackDescription;
        }

        var localizationKey = $"TextTemplate:{templateKey}:Description";
        var localized = localizer[localizationKey].Value;

        return string.IsNullOrWhiteSpace(localized) || string.Equals(localized, localizationKey, StringComparison.Ordinal)
            ? fallbackDescription
            : localized;
    }
}
