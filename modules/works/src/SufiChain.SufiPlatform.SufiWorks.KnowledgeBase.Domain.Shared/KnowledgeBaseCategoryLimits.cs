using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

/// <summary>
/// Knowledge-base category names and slugs are menu items. The menu columns are wider
/// (display name 256, slug 200), so these limits are enforced here and do not need a migration.
/// </summary>
public static class KnowledgeBaseCategoryLimits
{
    public static bool Applies(string? contextType, string? menuName)
    {
        return string.Equals(contextType, KnowledgeBaseConsts.CategoryMenuContextType, StringComparison.OrdinalIgnoreCase)
            && string.Equals(menuName, KnowledgeBaseConsts.CategoryMenuName, StringComparison.OrdinalIgnoreCase);
    }

    public static void Ensure(string? displayName, string? slug)
    {
        if (Length(displayName) > KnowledgeBaseConsts.MaxCategoryNameLength)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.CategoryNameTooLong)
                .WithData("Max", KnowledgeBaseConsts.MaxCategoryNameLength);
        }

        if (Length(slug) > KnowledgeBaseConsts.MaxCategorySlugLength)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.CategorySlugTooLong)
                .WithData("Max", KnowledgeBaseConsts.MaxCategorySlugLength);
        }
    }

    private static int Length(string? value) => string.IsNullOrWhiteSpace(value) ? 0 : value.Trim().Length;
}
