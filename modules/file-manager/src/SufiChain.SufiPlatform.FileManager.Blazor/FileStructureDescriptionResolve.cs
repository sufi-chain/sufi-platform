using SufiChain.SufiPlatform.Data;

namespace SufiChain.SufiPlatform.FileManager.Blazor;

/// <summary>
/// Picks the seeded description localization key when the stored value is English text.
/// </summary>
public static class FileStructureDescriptionResolve
{
    public static string KeyToLocalize(string? structureKey, string? stored)
    {
        if (string.IsNullOrWhiteSpace(structureKey))
        {
            return stored ?? string.Empty;
        }

        var seeded = BusinessLocalizationKeys.FileStructureDescription(structureKey);
        if (string.IsNullOrWhiteSpace(stored) ||
            !FileStructureLocalizationHelper.IsBusinessLocalizationKey(stored))
        {
            return seeded;
        }

        return stored;
    }
}
