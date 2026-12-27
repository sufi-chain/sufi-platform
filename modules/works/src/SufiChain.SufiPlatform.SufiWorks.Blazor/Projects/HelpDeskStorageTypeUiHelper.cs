using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.Features;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public static class HelpDeskStorageTypeUiHelper
{
    public static async Task<IReadOnlyList<StorageType>> GetAllowedStorageTypesAsync(IFeatureChecker featureChecker)
    {
        var allowed = new List<StorageType> { StorageType.None };

        if (await featureChecker.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBaseStorageLocalOnly))
        {
            allowed.Add(StorageType.LocalOnly);
        }

        if (await featureChecker.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBaseStorageGitBacked))
        {
            allowed.Add(StorageType.GitBacked);
        }

        return allowed;
    }

    public static string NormalizeSelection(string? value, IReadOnlyList<StorageType> allowedStorageTypes)
    {
        if (Enum.TryParse<StorageType>(value, out var parsed) && allowedStorageTypes.Contains(parsed))
        {
            return parsed.ToString();
        }

        return StorageType.None.ToString();
    }
}
