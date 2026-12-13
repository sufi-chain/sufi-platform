using Microsoft.Extensions.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Localization;

/// <summary>
/// Starter pages store a localization key when the seed resource was missing.
/// Display paths resolve that key; a real title is left unchanged.
/// </summary>
public static class CmsSeedTitles
{
    public static string Localize(IStringLocalizer localizer, string? title)
    {
        if (string.IsNullOrEmpty(title) || !title.StartsWith("Seed:", StringComparison.Ordinal))
        {
            return title ?? string.Empty;
        }

        var localized = localizer[title];
        return localized.ResourceNotFound ? title : localized.Value;
    }
}
